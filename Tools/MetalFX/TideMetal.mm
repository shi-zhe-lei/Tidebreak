// Unity native rendering event for Metal 3 command buffers. Compile as Objective-C++
// with manual retain/release and Objective-C exceptions. The Unity PluginAPI headers
// are sufficient. Dynamic dispatch keeps MetalFX optional on older macOS versions.
#include "IUnityInterface.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsMetal.h"

#if __has_feature(objc_arc)
#error TideMetal.mm requires -fno-objc-arc
#endif

extern "C" void* dlopen(const char*,int);
extern "C" Class objc_getClass(const char*);
extern "C" void* malloc(__SIZE_TYPE__);
extern "C" void free(void*);

#if __OBJC_BOOL_IS_BOOL
using TBBool=bool;
#else
using TBBool=signed char;
#endif
using TBSize=unsigned long; // NSUInteger on macOS x86_64 and arm64.

// Signatures mirror Metal/MTLTexture.h and the MetalFX spatial, temporal and
// frame interpolation headers in the macOS 26 SDK. No weak class references.
@protocol TBReference
- (id)retain;
- (void)release;
- (id)autorelease;
- (id)init;
@end

@protocol TBTexture
- (id<MTLDevice>)device;
- (TBSize)width;
- (TBSize)height;
- (TBSize)pixelFormat;
- (TBSize)textureType;
- (TBSize)sampleCount;
- (TBSize)storageMode;
- (TBSize)usage;
@end

@protocol TBEffect<TBReference>
@property(nonatomic,readonly) TBSize colorTextureUsage,outputTextureUsage;
@property(nonatomic,retain) id<TBTexture> colorTexture,outputTexture;
- (void)encodeToCommandBuffer:(id<MTLCommandBuffer>)buffer;
@end

@protocol TBScale<TBEffect>
@property(nonatomic) TBSize inputContentWidth,inputContentHeight;
@end

@protocol TBMotion<TBEffect>
@property(nonatomic,readonly) TBSize depthTextureUsage,motionTextureUsage;
@property(nonatomic,retain) id<TBTexture> depthTexture,motionTexture;
@property(nonatomic) float motionVectorScaleX,motionVectorScaleY,jitterOffsetX,jitterOffsetY;
@property(nonatomic,getter=isDepthReversed) TBBool depthReversed;
@end

@protocol TBTemporal<TBScale,TBMotion>
@property(nonatomic) float preExposure;
@property(nonatomic) TBBool reset;
@end

@protocol TBFrames<TBMotion>
@property(nonatomic,retain) id<TBTexture> prevColorTexture;
@property(nonatomic) float nearPlane,farPlane,fieldOfView,aspectRatio,deltaTime;
@property(nonatomic) TBBool shouldResetHistory;
@end

@protocol TBDescriptor<TBReference>
+ (id<TBReference>)alloc;
+ (TBBool)respondsToSelector:(SEL)selector;
+ (TBBool)supportsDevice:(id<MTLDevice>)device;
@property(nonatomic) TBSize colorTextureFormat,outputTextureFormat,depthTextureFormat,motionTextureFormat;
@property(nonatomic) TBSize inputWidth,inputHeight,outputWidth,outputHeight;
@property(nonatomic) long colorProcessingMode;
@property(nonatomic,getter=isAutoExposureEnabled) TBBool autoExposureEnabled;
- (id<TBScale>)newSpatialScalerWithDevice:(id<MTLDevice>)device;
- (id<TBTemporal>)newTemporalScalerWithDevice:(id<MTLDevice>)device;
- (id<TBFrames>)newFrameInterpolatorWithDevice:(id<MTLDevice>)device;
@end

struct Frame
{
    void *source,*scaled,*previous,*depth,*motion,*middle;
    int flags,serial;
    float nearZ,farZ,fovRadians,aspect,deltaSeconds;
    float jitterX,jitterY;
};
static_assert(sizeof(Frame)==88 && __builtin_offsetof(Frame,flags)==48 &&
              __builtin_offsetof(Frame,deltaSeconds)==72 && __builtin_offsetof(Frame,jitterX)==76 &&
              __builtin_offsetof(Frame,jitterY)==80,"Unexpected managed frame layout");

namespace
{
    enum { Spatial=1,Interpolation=2,Reset=4,ReversedZ=8,HDR=16,Temporal=32,
           Features=Spatial|Interpolation|Temporal };
    enum : TBSize { R32Float=55,RG16Float=65,RGBA16Float=115,Private=2,Texture2D=2 };
    using Texture=id<TBTexture>;
    using Descriptor=Class<TBDescriptor>;

    IUnityInterfaces* registry;
    IUnityGraphics* graphics;
    struct MetalAPI
    {
        id<MTLDevice> (*device)();
        id<MTLCommandBuffer> (*buffer)();
        void (*endEncoder)();
    } metal;
    Descriptor spatialClass,interpolationClass,temporalClass;
    int capabilities,state;
    id<TBScale> spatial;
    id<TBTemporal> temporal;
    id<TBFrames> interpolator;
    int serial;
    bool resetNext=true,resetTemporal=true;
    struct Shape
    {
        TBSize w,h,outW,outH;
        bool hdr;
        bool differs(const Shape& other) const
        {
            return w!=other.w || h!=other.h || outW!=other.outW ||
                   outH!=other.outH || hdr!=other.hdr;
        }
    } scaleShape,frameShape,temporalShape;

    int readState() { return __atomic_load_n(&state,__ATOMIC_ACQUIRE); }
    void record(int bits,bool encoded)
    {
        if(encoded) __atomic_fetch_or(&state,bits,__ATOMIC_RELEASE);
        else
        {
            __atomic_fetch_or(&state,(bits&Features)<<8,__ATOMIC_RELEASE);
            __atomic_fetch_and(&state,~(bits&Features),__ATOMIC_RELEASE);
        }
    }

    void clearEffects()
    {
        // Failure bits survive deactivation and graphics device resets.
        __atomic_fetch_and(&state,Features<<8,__ATOMIC_RELEASE);
        resetNext=resetTemporal=true;
        id<TBScale> oldScale=spatial;
        id<TBTemporal> oldTemporal=temporal;
        id<TBFrames> oldFrames=interpolator;
        spatial=nullptr;
        temporal=nullptr;
        interpolator=nullptr;
        [oldScale release];
        [oldTemporal release];
        [oldFrames release];
    }

    bool supported(Descriptor type,id<MTLDevice> device)
    {
        @try
        {
            return type && [type respondsToSelector:@selector(supportsDevice:)] &&
                   [type supportsDevice:device];
        }
        @catch(id) { return false; }
    }

    void UNITY_INTERFACE_API deviceEvent(UnityGfxDeviceEventType event)
    {
        @autoreleasepool
        {
            __atomic_store_n(&capabilities,0,__ATOMIC_RELEASE);
            metal={};
            @try
            {
                clearEffects();
                if(event!=kUnityGfxDeviceEventInitialize && event!=kUnityGfxDeviceEventAfterReset) return;
                if(!registry || !graphics || graphics->GetRenderer()!=kUnityGfxRendererMetal) return;
                // Get<T>() resolves the V2 or V1 interface GUID from Unity's own headers.
                if(auto* v2=registry->Get<IUnityGraphicsMetalV2>())
                    metal={v2->MetalDevice,v2->CurrentCommandBuffer,v2->EndCurrentCommandEncoder};
                else if(auto* v1=registry->Get<IUnityGraphicsMetalV1>())
                    metal={v1->MetalDevice,v1->CurrentCommandBuffer,v1->EndCurrentCommandEncoder};
                if(!metal.device || !metal.buffer || !metal.endEncoder) return;
                id<MTLDevice> device=metal.device();
                if(!device) return;
                // Keep the system framework mapped for the process lifetime. RTLD_LAZY | RTLD_LOCAL.
                static void* framework=nullptr;
                if(!framework) framework=dlopen("/System/Library/Frameworks/MetalFX.framework/MetalFX",1|4);
                if(!framework) return;
                spatialClass=(Descriptor)objc_getClass("MTLFXSpatialScalerDescriptor");
                temporalClass=(Descriptor)objc_getClass("MTLFXTemporalScalerDescriptor");
                interpolationClass=(Descriptor)objc_getClass("MTLFXFrameInterpolatorDescriptor");
                int mask=(supported(spatialClass,device)?Spatial:0) |
                         (supported(temporalClass,device)?Temporal:0) |
                         (supported(interpolationClass,device)?Interpolation:0);
                __atomic_store_n(&capabilities,mask,__ATOMIC_RELEASE);
            }
            @catch(id) { metal={}; }
        }
    }

    bool valid(Texture t,id<MTLDevice> device,TBSize format)
    {
        return t && t.device==device && t.pixelFormat==format && t.textureType==Texture2D &&
               t.sampleCount==1 && t.width>0 && t.height>0;
    }
    bool sameSize(Texture a,Texture b) { return a.width==b.width && a.height==b.height; }
    // Validate both offsets before passing a bad projection into MetalFX history.
    bool validJitter(const Frame& args)
    {
        return args.jitterX>=-__FLT_MAX__ && args.jitterX<=__FLT_MAX__ &&
               args.jitterY>=-__FLT_MAX__ && args.jitterY<=__FLT_MAX__;
    }
    bool permits(Texture texture,TBSize required)
    {
        const TBSize usage=texture.usage;
        return usage==0 || (usage&required)==required;
    }

    id<TBDescriptor> makeDescriptor(Descriptor type,const Shape& shape)
    {
        id<TBDescriptor> d=(id<TBDescriptor>)[[[type alloc] init] autorelease];
        d.inputWidth=shape.w; d.inputHeight=shape.h;
        d.outputWidth=shape.outW; d.outputHeight=shape.outH;
        d.colorTextureFormat=RGBA16Float;
        d.outputTextureFormat=RGBA16Float;
        return d;
    }

    bool upscale(const Frame& args,id<MTLDevice> device,id<MTLCommandBuffer> cmd)
    {
        Texture input=(Texture)args.source,output=(Texture)args.scaled;
        if(!valid(input,device,RGBA16Float) || !valid(output,device,RGBA16Float) ||
           input==output || output.storageMode!=Private ||
           input.width>output.width || input.height>output.height) return false;
        Shape shape{input.width,input.height,output.width,output.height,(args.flags&HDR)!=0};
        if(!spatial || scaleShape.differs(shape))
        {
            [spatial release];
            spatial=nullptr;
            id<TBDescriptor> d=makeDescriptor(spatialClass,shape);
            d.colorProcessingMode=shape.hdr?2:1;
            spatial=[d newSpatialScalerWithDevice:device];
            if(!spatial) return false;
            scaleShape=shape;
            spatial.inputContentWidth=shape.w;
            spatial.inputContentHeight=shape.h;
        }
        if(!permits(input,spatial.colorTextureUsage) || !permits(output,spatial.outputTextureUsage)) return false;
        spatial.colorTexture=input;
        spatial.outputTexture=output;
        [spatial encodeToCommandBuffer:cmd];
        return true;
    }

    // The temporal scaler owns its history. Its colour, depth and motion inputs
    // use the same render grid, with a separate private full-size destination.
    bool reconstruct(const Frame& args,id<MTLDevice> device,id<MTLCommandBuffer> cmd)
    {
        Texture input=(Texture)args.source,output=(Texture)args.scaled;
        Texture motion=(Texture)args.motion,depth=(Texture)args.depth;
        if(!valid(input,device,RGBA16Float) || !valid(output,device,RGBA16Float) ||
           !valid(depth,device,R32Float) || !valid(motion,device,RG16Float) ||
           input==output || output.storageMode!=Private ||
           input.width>output.width || input.height>output.height ||
           !sameSize(input,depth) || !sameSize(input,motion) ||
           !validJitter(args)) return false;
        Shape shape{input.width,input.height,output.width,output.height,(args.flags&HDR)!=0};
        if(!temporal || temporalShape.differs(shape))
        {
            [temporal release];
            temporal=nullptr;
            id<TBDescriptor> d=makeDescriptor(temporalClass,shape);
            d.depthTextureFormat=R32Float;
            d.motionTextureFormat=RG16Float;
            // Unity supplies linear colour without a separate exposure texture.
            d.autoExposureEnabled=true;
            temporal=[d newTemporalScalerWithDevice:device];
            if(!temporal) return false;
            temporalShape=shape;
            resetTemporal=true;
            temporal.inputContentWidth=shape.w;
            temporal.inputContentHeight=shape.h;
            temporal.preExposure=1;
            // Shared velocity texture uses previous-minus-current OUTPUT pixels.
            // Temporal history reprojects in input colour pixels. Scale axes
            // independently because integer render sizes can round differently.
            temporal.motionVectorScaleX=float(shape.w)/float(shape.outW);
            temporal.motionVectorScaleY=float(shape.h)/float(shape.outH);
        }
        if(!permits(input,temporal.colorTextureUsage) || !permits(depth,temporal.depthTextureUsage) ||
           !permits(motion,temporal.motionTextureUsage) || !permits(output,temporal.outputTextureUsage))
            return false;
        temporal.colorTexture=input;
        temporal.depthTexture=depth;
        temporal.motionTexture=motion;
        temporal.outputTexture=output;
        temporal.depthReversed=(args.flags&ReversedZ)!=0;
        // Sampling jitter is in top-left-origin input pixels, excluded from motion.
        temporal.jitterOffsetX=args.jitterX;
        temporal.jitterOffsetY=args.jitterY;
        temporal.reset=resetTemporal || (args.flags&Reset)!=0;
        [temporal encodeToCommandBuffer:cmd];
        resetTemporal=false;
        return true;
    }

    bool generate(const Frame& args,id<MTLDevice> device,id<MTLCommandBuffer> cmd)
    {
        Texture color=(Texture)args.scaled,previous=(Texture)args.previous;
        Texture motion=(Texture)args.motion,depth=(Texture)args.depth,output=(Texture)args.middle;
        if(!valid(color,device,RGBA16Float) || !valid(depth,device,R32Float) ||
           !valid(motion,device,RG16Float) || !valid(output,device,RGBA16Float) ||
           !sameSize(color,output) || !sameSize(depth,motion) || color==output ||
           output.storageMode!=Private || depth.width>color.width || depth.height>color.height)
            return false;
        if(!validJitter(args) ||
           !(args.nearZ>0 && args.farZ>args.nearZ && args.aspect>0 &&
             args.fovRadians>0 && args.fovRadians<3.14159265f && args.deltaSeconds>0)) return false;

        // The input size describes motion and depth. Both real colours use output resolution.
        Shape shape{depth.width,depth.height,output.width,output.height,false};
        if(!interpolator || frameShape.differs(shape))
        {
            [interpolator release];
            interpolator=nullptr;
            id<TBDescriptor> d=makeDescriptor(interpolationClass,shape);
            d.depthTextureFormat=R32Float;
            d.motionTextureFormat=RG16Float;
            interpolator=[d newFrameInterpolatorWithDevice:device];
            if(!interpolator) return false;
            frameShape=shape;
            resetNext=true;
        }
        const bool reset=resetNext || (args.flags&Reset)!=0;
        if(!previous && reset) previous=color;
        if(!valid(previous,device,RGBA16Float) || !sameSize(previous,color) ||
           previous==output || (!reset && previous==color)) return false;
        if(!permits(color,interpolator.colorTextureUsage) || !permits(previous,interpolator.colorTextureUsage) ||
           !permits(depth,interpolator.depthTextureUsage) || !permits(motion,interpolator.motionTextureUsage) ||
           !permits(output,interpolator.outputTextureUsage)) return false;

        interpolator.colorTexture=color;
        interpolator.prevColorTexture=previous;
        interpolator.motionTexture=motion;
        interpolator.depthTexture=depth;
        interpolator.outputTexture=output;
        interpolator.nearPlane=args.nearZ;
        interpolator.farPlane=args.farZ;
        interpolator.fieldOfView=args.fovRadians*57.29577951308232f;
        interpolator.aspectRatio=args.aspect;
        interpolator.deltaTime=args.deltaSeconds;
        interpolator.depthReversed=(args.flags&ReversedZ)!=0;
        // Caller supplies previous minus current positions in upper-left-origin pixel coordinates.
        interpolator.motionVectorScaleX=1;interpolator.motionVectorScaleY=1;
        interpolator.jitterOffsetX=args.jitterX;
        interpolator.jitterOffsetY=args.jitterY;
        interpolator.shouldResetHistory=reset;
        [interpolator encodeToCommandBuffer:cmd];
        resetNext=false;
        return true;
    }

    void execute(const Frame& args)
    {
        int requested=args.flags&Features;
        if(serial!=args.serial) { clearEffects(); serial=args.serial; }
        if(!(requested&Interpolation)) resetNext=true;
        if(!(requested&Temporal)) resetTemporal=true;
        // Temporal owns the scaled output and cannot share this event with other effects.
        if((requested&Temporal) && requested!=Temporal) { record(Temporal,false); return; }
        requested&=~(readState()>>8);
        if(!requested) return;
        const int supportedMask=__atomic_load_n(&capabilities,__ATOMIC_ACQUIRE);
        if(requested&~supportedMask) record(requested&~supportedMask,false);
        requested&=supportedMask;
        if(!requested) return;
        // MetalFX makes its own encoders. Never commit or present Unity's command buffer here.
        metal.endEncoder();
        id<MTLCommandBuffer> cmd=metal.buffer();
        id<MTLDevice> device=metal.device();
        if(!cmd || !device) { record(requested,false);return; }
        if(requested&Temporal)
        {
            @try { record(Temporal,reconstruct(args,device,cmd)); }
            @catch(id) { record(Temporal,false); }
            return;
        }
        if(requested&Spatial)
        {
            @try { record(Spatial,upscale(args,device,cmd)); }
            @catch(id) { record(Spatial,false); }
        }
        if(requested&Interpolation)
        {
            // The caller prefilled scaled and middle, so an independent stage can still run.
            @try { record(Interpolation,generate(args,device,cmd)); }
            @catch(id) { record(Interpolation,false); }
        }
    }

    void drop(Frame* frame)
    {
        if(!frame) return;
        [(id<TBReference>)frame->source release];
        [(id<TBReference>)frame->scaled release];
        [(id<TBReference>)frame->previous release];
        [(id<TBReference>)frame->depth release];
        [(id<TBReference>)frame->motion release];
        [(id<TBReference>)frame->middle release];
        free(frame);
    }

    void UNITY_INTERFACE_API renderEvent(int eventId,void* payload)
    {
        @autoreleasepool
        {
            auto* frame=static_cast<Frame*>(payload);
            @try
            {
                if(eventId==0) clearEffects();
                else if(eventId==1 && frame) execute(*frame);
            }
            @catch(id) { if(frame) record(frame->flags&Features,false); }
            @finally { drop(frame); }
        }
    }
}

extern "C" void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* interfaces)
{
    registry=interfaces;
    graphics=registry?registry->Get<IUnityGraphics>():nullptr;
    if(graphics) graphics->RegisterDeviceEventCallback(deviceEvent);
    deviceEvent(kUnityGfxDeviceEventInitialize);
}

extern "C" void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload()
{
    if(graphics) graphics->UnregisterDeviceEventCallback(deviceEvent);
    deviceEvent(kUnityGfxDeviceEventShutdown);
    graphics=nullptr;
    registry=nullptr;
}

extern "C" UNITY_INTERFACE_EXPORT int TBMetalCapabilities()
{
    return __atomic_load_n(&capabilities,__ATOMIC_ACQUIRE);
}
extern "C" UNITY_INTERFACE_EXPORT int TBMetalFrameSize() { return int(sizeof(Frame)); }
extern "C" UNITY_INTERFACE_EXPORT int TBMetalState() { return readState(); }
extern "C" UNITY_INTERFACE_EXPORT void* TBMetalGetEvent()
{
    UnityRenderingEventAndData callback=renderEvent;
    return reinterpret_cast<void*>(callback);
}

// A command buffer may outlive the C# staging struct and its RenderTextures.
// Ownership passes to the callback on enqueue, otherwise the caller discards it.
extern "C" UNITY_INTERFACE_EXPORT void* TBMetalPrepare(const Frame* args)
{
    if(!args || !(args->flags&Features)) return nullptr;
    Frame* f=static_cast<Frame*>(malloc(sizeof(Frame)));
    if(!f){ record(args->flags&Features,false);return nullptr; }
    *f=*args;
    f->source=f->scaled=f->previous=f->depth=f->motion=f->middle=nullptr;
    @try
    {
        // Standalone interpolation consumes the resolved colour in scaled.
        if(f->flags&(Spatial|Temporal)) f->source=[(id<TBReference>)args->source retain];
        f->scaled=[(id<TBReference>)args->scaled retain];
        f->previous=[(id<TBReference>)args->previous retain];
        f->depth=[(id<TBReference>)args->depth retain];
        f->motion=[(id<TBReference>)args->motion retain];
        f->middle=[(id<TBReference>)args->middle retain];
        return f;
    }
    @catch(id)
    {
        record(args->flags&Features,false);
        drop(f);
        return nullptr;
    }
}

extern "C" UNITY_INTERFACE_EXPORT void TBMetalDiscard(void* payload)
{
    drop(static_cast<Frame*>(payload));
}
