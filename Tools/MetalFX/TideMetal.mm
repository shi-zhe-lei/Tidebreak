// Unity native rendering event for Metal 3 command buffers. Compile as Objective-C++
// with manual retain/release and Objective-C exceptions. The Unity PluginAPI headers
// are sufficient. Dynamic dispatch keeps MetalFX optional on older macOS versions.
#include "IUnityInterface.h"
#include "IUnityLog.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsMetal.h"

#if __has_feature(objc_arc)
#error TideMetal.mm requires -fno-objc-arc
#endif

extern "C" void* dlopen(const char*,int);
extern "C" Class objc_getClass(const char*);
extern "C" void* malloc(__SIZE_TYPE__);
extern "C" void free(void*);
extern "C" int snprintf(char*,__SIZE_TYPE__,const char*,...) __attribute__((format(printf,3,4)));
extern "C" long write(int,const void*,__SIZE_TYPE__);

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

@protocol TBTexture<TBReference>
- (id<MTLDevice>)device;
- (TBSize)width;
- (TBSize)height;
- (TBSize)pixelFormat;
- (TBSize)textureType;
- (TBSize)sampleCount;
- (TBSize)storageMode;
- (TBSize)usage;
- (TBBool)isFramebufferOnly;
@end

// Only needed for Unity textures whose storage/usage cannot bind to MetalFX.
// All transfers are same-size, same-format, single-sample 2D copies.
@protocol TBTextureDescriptor
+ (id<TBTextureDescriptor>)texture2DDescriptorWithPixelFormat:(TBSize)format
    width:(TBSize)w height:(TBSize)h mipmapped:(TBBool)mip;
@property(nonatomic) TBSize storageMode,usage;
@end

@protocol TBAllocator
- (id<TBTexture>)newTextureWithDescriptor:(id<TBTextureDescriptor>)descriptor;
@end

@protocol TBBlit
- (void)copyFromTexture:(id<TBTexture>)source toTexture:(id<TBTexture>)target;
- (void)endEncoding;
@end

@protocol TBCommands
- (id<TBBlit>)blitCommandEncoder;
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
    enum : TBSize { R32Float=55,RG16Float=65,RGBA16Float=115,Private=2,Memoryless=3,Texture2D=2 };
    using Texture=id<TBTexture>;
    using Descriptor=Class<TBDescriptor>;

    IUnityInterfaces* registry;
    IUnityGraphics* graphics;
    IUnityLog* logger;
    struct MetalAPI
    {
        id<MTLDevice> (*device)();
        id<MTLCommandBuffer> (*buffer)();
        void (*endEncoder)();
    } metal;
    Descriptor spatialClass,interpolationClass,temporalClass;
    int capabilities;

    // Public fault IDs. The low 24 bits contain one byte per feature (0 idle,
    // 255 encoded, otherwise a stage below). The high 32 bits are the minimum
    // accepted serial. Update both together so even an in-flight old encoder
    // cannot publish a stale failure after the main thread requests a retry.
    enum Fault { NoDevice=1, NoBuffer=2, Payload=3, Parameters=4, Colour=5, Destination=6,
        Previous=7, Depth=8, Motion=9, Configuration=10, Creation=11, StageInput=12,
        StageOutput=13, CopyInput=14, CopyOutput=15, Bind=16, Encode=17, Unexpected=18,
        WrongDevice=19 };
    using Status=unsigned long long;
    constexpr int Encoded=255;
    constexpr int featureBits[]={Spatial,Interpolation,Temporal};
    Status status;

    struct Staging
    {
        Texture colour,previous,depth,motion,output;
        void clear()
        {
            [colour release]; [previous release]; [depth release]; [motion release]; [output release];
            colour=previous=depth=motion=output=nullptr;
        }
    } spatialTextures,temporalTextures,frameTextures;
    id<TBScale> spatial;
    id<TBTemporal> temporal;
    id<TBFrames> interpolator;
    int serial,missingBuffers;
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

    Status snapshot() { return __atomic_load_n(&status,__ATOMIC_ACQUIRE); }
    bool publish(Status& old,Status updated)
    {
        return __atomic_compare_exchange_n(&status,&old,updated,false,__ATOMIC_ACQ_REL,__ATOMIC_ACQUIRE);
    }
    int firstSerial(Status s) { return int(s>>32); }
    int shift(int bit) { return bit==Spatial?0:bit==Interpolation?8:16; }
    int code(Status s,int bit) { return int(s>>shift(bit)) & 255; }
    Status replace(Status s,int bit,int value)
    {
        const int n=shift(bit);
        return (s & ~(Status(255)<<n)) | (Status(value)<<n);
    }
    int readState()
    {
        const Status current=snapshot();
        int mask=0;
        for(int bit:featureBits)
        {
            const int value=code(current,bit);
            if(value) mask|=value==Encoded?bit:bit<<8;
        }
        return mask;
    }
    // Return just the transitions won by this caller, for one warning per fault.
    int record(int bits,int error,int eventSerial)
    {
        Status old=snapshot();
        do
        {
            if(eventSerial<firstSerial(old)) return 0;
            int changed=0;
            Status next=old;
            for(int bit:featureBits)
            {
                const int current=code(old,bit);
                if((bits&bit) && (!current || current==Encoded))
                {
                    next=replace(next,bit,error?error:Encoded);
                    changed|=bit;
                }
            }
            if(next==old) return 0;
            if(publish(old,next)) return changed;
        } while(true);
    }

    constexpr int WarningSize=1792;

    // Keep only the first sanitized warning for each active fault. A retry
    // invalidates its slot without waiting on the renderer. The upper word
    // identifies the first valid serial, the lower word the saved serial + 1.
    struct Detail
    {
        Status key;
        unsigned char busy;
        int stage,length;
        char text[WarningSize];

        Status load() const { return __atomic_load_n(&key,__ATOMIC_ACQUIRE); }

        void forget(int minimum)
        {
            __atomic_store_n(&key,Status(minimum)<<32,__ATOMIC_RELEASE);
        }

        void save(int feature,int eventSerial,int error,const char* value,int count)
        {
            if(__atomic_test_and_set(&busy,__ATOMIC_ACQUIRE)) return;
            Status expected=load();
            if(!unsigned(expected) && eventSerial>=firstSerial(expected) && code(snapshot(),feature)==error)
            {
                stage=error;
                length=count;
                __builtin_memcpy(text,value,count);
                const Status ready=expected | (Status(eventSerial)+1);
                // If a retry raced this copy, leave the slot invalid.
                __atomic_compare_exchange_n(&key,&expected,ready,false,__ATOMIC_RELEASE,__ATOMIC_RELAXED);
            }
            __atomic_clear(&busy,__ATOMIC_RELEASE);
        }

        int read(int feature,char* dst,int size)
        {
            const Status ready=load();
            if(!unsigned(ready) || __atomic_test_and_set(&busy,__ATOMIC_ACQUIRE)) return 0;
            int copied=0;
            if(load()==ready && code(snapshot(),feature)==stage)
            {
                copied=length<size?length:size-1;
                __builtin_memcpy(dst,text,copied);
                if(load()!=ready) copied=0;
            }
            dst[copied]=0;
            __atomic_clear(&busy,__ATOMIC_RELEASE);
            return copied;
        }
    } details[3];

    Detail& detail(int bit) { return details[shift(bit)/8]; }

    // Called from the managed thread. Render objects remain owned exclusively
    // by the rendering thread, which recreates them on the new serial.
    void retry(int bits,int minimum)
    {
        if(!(bits&Features) || minimum<0) return;
        Status old=snapshot();
        do
        {
            if(minimum<firstSerial(old)) return;
            Status next=(old & 0xFFFFFFull) | (Status(minimum)<<32);
            for(int bit:featureBits) if(bits&bit)
            {
                detail(bit).forget(minimum);
                next=replace(next,bit,0);
            }
            if(publish(old,next)) return;
        } while(true);
    }

    void invalidateHistory()
    {
        // Clearing the active objects never clears a fault or the retry barrier.
        Status old=snapshot();
        do
        {
            Status next=old;
            for(int bit:featureBits) if(code(old,bit)==Encoded) next=replace(next,bit,0);
            if(next==old || publish(old,next)) break;
        } while(true);
        resetNext=resetTemporal=true;
    }

    void clearEffects()
    {
        invalidateHistory();
        missingBuffers=0;
        id<TBScale> oldScale=spatial;
        id<TBTemporal> oldTemporal=temporal;
        id<TBFrames> oldFrames=interpolator;
        spatial=nullptr;
        temporal=nullptr;
        interpolator=nullptr;
        [oldScale release];
        [oldTemporal release];
        [oldFrames release];
        spatialTextures.clear(); temporalTextures.clear(); frameTextures.clear();
    }

    struct Warning
    {
        char text[WarningSize];
        TBSize used;

        void append(int count)
        {
            if(count>0)
                used=TBSize(count)<sizeof(text)-used?used+TBSize(count):sizeof(text)-1;
        }

        void describe(const char* role,void* ptr,id<MTLDevice> device,TBSize required)
        {
            @try
            {
                Texture t=(Texture)ptr;
                if(!t) { append(snprintf(text+used,sizeof(text)-used," %s=nil",role));return; }
                append(snprintf(text+used,sizeof(text)-used,
                    " %s=%lux%lu(format=%lu usage=0x%lx need=0x%lx storage=%lu type=%lu samples=%lu framebufferOnly=%d sameDevice=%d)",
                    role,t.width,t.height,t.pixelFormat,t.usage,required,t.storageMode,t.textureType,
                    t.sampleCount,int([t isFramebufferOnly]),device?int(t.device==device):-1));
            }
            @catch(id) { append(snprintf(text+used,sizeof(text)-used," %s=unreadable",role)); }
        }

        void emit()
        {
            if(logger && logger->Log) logger->Log(kUnityLogTypeWarning,text,"TideMetal.mm",0);
            else
            {
                text[used]='\n';
                write(2,text,used+1);
            }
        }
    };

    void fault(const Frame& args,int bits,int stage,id exception=nullptr,id<MTLDevice> device=nullptr)
    {
        const int changed=record(bits,stage,args.serial);
        if(!changed) return;
        // Only the first transition into failure logs, including after an explicit retry.
        @autoreleasepool
        {
            Warning w;
            w.used=0; w.text[0]=0;
            w.append(snprintf(w.text,sizeof(w.text),
                "TIDEBREAK_METALFX_FAULT features=%d stage=%d serial=%d hdr=%d reversedZ=%d reset=%d",
                changed,stage,args.serial,int((args.flags&HDR)!=0),int((args.flags&ReversedZ)!=0),
                int((args.flags&Reset)!=0)));
            // Exception descriptions may contain file paths or texture labels.
            // Only export a fixed signal alongside the stage and numeric fields.
            if(exception) w.append(snprintf(w.text+w.used,sizeof(w.text)-w.used," exception=1"));
            if(stage!=Payload)
            {
                @try
                {
                    id<TBEffect> effect=(changed&Temporal)?(id<TBEffect>)temporal:
                                        (changed&Spatial)?(id<TBEffect>)spatial:(id<TBEffect>)interpolator;
                    id<TBMotion> vectors=(changed&Temporal)?(id<TBMotion>)temporal:(id<TBMotion>)interpolator;
                    if(changed&(Temporal|Spatial))
                    {
                        w.describe("input",args.source,device,effect.colorTextureUsage);
                        w.describe("output",args.scaled,device,effect.outputTextureUsage);
                    }
                    if(changed&Interpolation)
                    {
                        w.describe("real",args.scaled,device,interpolator.colorTextureUsage);
                        w.describe("previous",args.previous,device,interpolator.colorTextureUsage);
                        w.describe("middle",args.middle,device,interpolator.outputTextureUsage);
                    }
                    if(changed&(Temporal|Interpolation))
                    {
                        w.describe("depth",args.depth,device,vectors.depthTextureUsage);
                        w.describe("motion",args.motion,device,vectors.motionTextureUsage);
                    }
                }
                @catch(id) { /* An unavailable property must not hide the original stage. */ }
            }
            for(int bit:featureBits) if(changed&bit)
                detail(bit).save(bit,args.serial,stage,w.text,int(w.used));
            w.emit();
        }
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

    bool sameSize(Texture a,Texture b) { return a.width==b.width && a.height==b.height; }
    // Validate both offsets before passing a bad projection into MetalFX history.
    bool validJitter(const Frame& args)
    {
        return args.jitterX>=-__FLT_MAX__ && args.jitterX<=__FLT_MAX__ &&
               args.jitterY>=-__FLT_MAX__ && args.jitterY<=__FLT_MAX__;
    }
    // Only the temporal path defers input staging. Allocate/validate every
    // resource first, then copy all incompatible inputs in a single encoder.
    struct TemporalInputs
    {
        struct Pair { Texture source,target; } copies[3];
        int count=0;

        bool enqueue(Texture source,Texture target)
        {
            if(count==3) return false;
            copies[count++]={source,target};
            return true;
        }

        bool encode(id<MTLCommandBuffer> cmd) const
        {
            id<TBBlit> blit=[(id<TBCommands>)cmd blitCommandEncoder];
            if(!blit) return false;
            @try
            {
                for(int i=0;i<count;i++)
                    [blit copyFromTexture:copies[i].source toTexture:copies[i].target];
            }
            @finally { [blit endEncoding]; }
            return true;
        }
    };

    // Validate the native resource independently of the managed RenderTexture.
    // A blit cannot repair format, device, sample-count or memoryless mismatches.
    struct Job
    {
        id<MTLDevice> device;
        id<MTLCommandBuffer> cmd;
        int stage;

        bool valid(Texture t,TBSize format,int role)
        {
            stage=role;
            if(!t) return false;
            if(t.device!=device) { stage=WrongDevice; return false; }
            return t.pixelFormat==format && t.textureType==Texture2D && t.sampleCount==1 &&
                   t.width>0 && t.height>0 && t.storageMode!=Memoryless && ![t isFramebufferOnly];
        }

        bool copy(Texture source,Texture target,int operation)
        {
            if(source==target) return true;
            stage=operation;
            id<TBBlit> blit=[(id<TBCommands>)cmd blitCommandEncoder];
            if(!blit) return false;
            @try { [blit copyFromTexture:source toTexture:target]; }
            @finally { [blit endEncoding]; }
            return true;
        }

        // Inputs only require the scaler's minimum usage. The destination
        // additionally has to be private. Keep a private scratch slot per role
        // for the lifetime of this scaler and skip copies on compatible paths.
        bool adapt(Texture& value,Texture& scratch,TBSize required,bool output=false,
                   TemporalInputs* pending=nullptr)
        {
            stage=output?StageOutput:StageInput;
            if((!output || value.storageMode==Private) && (value.usage&required)==required)
                return true;
            const TBSize format=value.pixelFormat;
            if(!scratch || !sameSize(value,scratch) || scratch.pixelFormat!=format ||
               (scratch.usage&required)!=required)
            {
                [scratch release];
                scratch=nullptr;
                auto type=(Class<TBTextureDescriptor>)objc_getClass("MTLTextureDescriptor");
                id<TBTextureDescriptor> d=[type texture2DDescriptorWithPixelFormat:format
                    width:value.width height:value.height mipmapped:false];
                if(!d) return false;
                d.storageMode=Private;
                d.usage=required;
                scratch=[(id<TBAllocator>)device newTextureWithDescriptor:d];
                if(!scratch || scratch.storageMode!=Private || (scratch.usage&required)!=required)
                    return false;
            }
            if(!output)
            {
                bool ok=pending?pending->enqueue(value,scratch):copy(value,scratch,CopyInput);
                if(!ok) return false;
            }
            value=scratch;
            return true;
        }
    };

    id<TBDescriptor> makeDescriptor(Descriptor type,const Shape& shape)
    {
        id<TBDescriptor> d=(id<TBDescriptor>)[[[type alloc] init] autorelease];
        d.inputWidth=shape.w; d.inputHeight=shape.h;
        d.outputWidth=shape.outW; d.outputHeight=shape.outH;
        d.colorTextureFormat=RGBA16Float;
        d.outputTextureFormat=RGBA16Float;
        return d;
    }

    bool upscale(const Frame& args,Job& job)
    {
        Texture input=(Texture)args.source,output=(Texture)args.scaled;
        if(!job.valid(input,RGBA16Float,Colour) || !job.valid(output,RGBA16Float,Destination) ||
           input==output ||
           input.width>output.width || input.height>output.height) return false;
        Shape shape{input.width,input.height,output.width,output.height,(args.flags&HDR)!=0};
        if(!spatial || scaleShape.differs(shape))
        {
            [spatial release];
            spatial=nullptr;
            job.stage=Configuration;
            id<TBDescriptor> d=makeDescriptor(spatialClass,shape);
            d.colorProcessingMode=shape.hdr?2:1;
            if(!d) return false;
            job.stage=Creation;
            spatial=[d newSpatialScalerWithDevice:job.device];
            if(!spatial) return false;
            job.stage=Bind;
            scaleShape=shape;
            spatial.inputContentWidth=shape.w;
            spatial.inputContentHeight=shape.h;
        }
        Texture destination=output;
        job.stage=Bind;
        if(!job.adapt(input,spatialTextures.colour,spatial.colorTextureUsage) ||
           !job.adapt(output,spatialTextures.output,spatial.outputTextureUsage,true)) return false;
        job.stage=Bind;
        spatial.colorTexture=input;
        spatial.outputTexture=output;
        job.stage=Encode;
        [spatial encodeToCommandBuffer:job.cmd];
        return job.copy(output,destination,CopyOutput);
    }

    // Keep diagnostic formatting and its stack buffer off the per-frame path.
    __attribute__((cold,noinline))
    void logTemporal(const Shape& shape,bool colour,bool depth,bool motion,bool output)
    {
        if(!logger || !logger->Log) return;
        char line[224];
        snprintf(line,sizeof(line),
            "TIDEBREAK_METALFX_TEMPORAL input=%lux%lu output=%lux%lu colourCopy=%d depthCopy=%d motionCopy=%d inputEncoders=%d outputCopy=%d",
            shape.w,shape.h,shape.outW,shape.outH,int(colour),int(depth),int(motion),
            int(colour || depth || motion),int(output));
        logger->Log(kUnityLogTypeLog,line,"TideMetal.mm",0);
    }

    // The temporal scaler owns its history. Its colour, depth and motion inputs
    // use the same render grid, with a separate private full-size destination.
    bool reconstruct(const Frame& args,Job& job)
    {
        Texture input=(Texture)args.source,output=(Texture)args.scaled;
        Texture motion=(Texture)args.motion,depth=(Texture)args.depth;
        if(!job.valid(input,RGBA16Float,Colour) || !job.valid(output,RGBA16Float,Destination) ||
           input==output || input.width>output.width || input.height>output.height ||
           !job.valid(depth,R32Float,Depth) || !sameSize(input,depth) ||
           !job.valid(motion,RG16Float,Motion) || !sameSize(input,motion)) return false;
        job.stage=Parameters;
        if(!validJitter(args)) return false;
        Shape shape{input.width,input.height,output.width,output.height,(args.flags&HDR)!=0};
        const bool created=!temporal || temporalShape.differs(shape);
        if(created)
        {
            [temporal release];
            temporal=nullptr;
            job.stage=Configuration;
            id<TBDescriptor> d=makeDescriptor(temporalClass,shape);
            d.depthTextureFormat=R32Float;
            d.motionTextureFormat=RG16Float;
            // Unity supplies linear colour without a separate exposure texture.
            d.autoExposureEnabled=true;
            if(!d) return false;
            job.stage=Creation;
            temporal=[d newTemporalScalerWithDevice:job.device];
            if(!temporal) return false;
            job.stage=Bind;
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
        Texture destination=output;
        job.stage=Bind;
        TemporalInputs pending;
        if(!job.adapt(input,temporalTextures.colour,temporal.colorTextureUsage,false,&pending) ||
           !job.adapt(depth,temporalTextures.depth,temporal.depthTextureUsage,false,&pending) ||
           !job.adapt(motion,temporalTextures.motion,temporal.motionTextureUsage,false,&pending) ||
           !job.adapt(output,temporalTextures.output,temporal.outputTextureUsage,true)) return false;
        if(pending.count)
        {
            job.stage=CopyInput;
            if(!pending.encode(job.cmd)) return false;
        }
        job.stage=Bind;
        temporal.colorTexture=input;
        temporal.depthTexture=depth;
        temporal.motionTexture=motion;
        temporal.outputTexture=output;
        temporal.depthReversed=(args.flags&ReversedZ)!=0;
        // Sampling jitter is in top-left-origin input pixels, excluded from motion.
        temporal.jitterOffsetX=args.jitterX;
        temporal.jitterOffsetY=args.jitterY;
        temporal.reset=resetTemporal || (args.flags&Reset)!=0;
        job.stage=Encode;
        [temporal encodeToCommandBuffer:job.cmd];
        if(!job.copy(output,destination,CopyOutput)) return false;
        resetTemporal=false;
        // Report only the first successful encode of this scaler.
        if(created) logTemporal(shape,input!=(Texture)args.source,depth!=(Texture)args.depth,
                                motion!=(Texture)args.motion,output!=destination);
        return true;
    }

    bool generate(const Frame& args,Job& job)
    {
        Texture color=(Texture)args.scaled,previous=(Texture)args.previous;
        Texture motion=(Texture)args.motion,depth=(Texture)args.depth,output=(Texture)args.middle;
        if(!job.valid(color,RGBA16Float,Colour) ||
           !job.valid(output,RGBA16Float,Destination) || !sameSize(color,output) || color==output ||
           !job.valid(depth,R32Float,Depth) || depth.width>color.width || depth.height>color.height ||
           !job.valid(motion,RG16Float,Motion) || !sameSize(depth,motion))
            return false;
        job.stage=Parameters;
        if(!validJitter(args) ||
           !(args.nearZ>0 && args.farZ>args.nearZ && args.aspect>0 &&
             args.fovRadians>0 && args.fovRadians<3.14159265f && args.deltaSeconds>0)) return false;

        // The input size describes motion and depth. Both real colours use output resolution.
        Shape shape{depth.width,depth.height,output.width,output.height,false};
        if(!interpolator || frameShape.differs(shape))
        {
            [interpolator release];
            interpolator=nullptr;
            job.stage=Configuration;
            id<TBDescriptor> d=makeDescriptor(interpolationClass,shape);
            d.depthTextureFormat=R32Float;
            d.motionTextureFormat=RG16Float;
            if(!d) return false;
            job.stage=Creation;
            interpolator=[d newFrameInterpolatorWithDevice:job.device];
            if(!interpolator) return false;
            job.stage=Bind;
            frameShape=shape;
            resetNext=true;
        }
        const bool reset=resetNext || (args.flags&Reset)!=0;
        if(!previous && reset) previous=color;
        if(!job.valid(previous,RGBA16Float,Previous) || !sameSize(previous,color) ||
           previous==output || (!reset && previous==color)) return false;
        Texture destination=output;
        const bool repeat=previous==color;
        job.stage=Bind;
        if(!job.adapt(color,frameTextures.colour,interpolator.colorTextureUsage) ||
           (!repeat && !job.adapt(previous,frameTextures.previous,interpolator.colorTextureUsage)) ||
           !job.adapt(depth,frameTextures.depth,interpolator.depthTextureUsage) ||
           !job.adapt(motion,frameTextures.motion,interpolator.motionTextureUsage) ||
           !job.adapt(output,frameTextures.output,interpolator.outputTextureUsage,true)) return false;
        if(repeat) previous=color;
        job.stage=Bind;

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
        job.stage=Encode;
        [interpolator encodeToCommandBuffer:job.cmd];
        if(!job.copy(output,destination,CopyOutput)) return false;
        resetNext=false;
        return true;
    }

    void run(const Frame& args,Job& job,int bit,bool (*effect)(const Frame&,Job&))
    {
        job.stage=Unexpected;
        @try
        {
            const bool ok=effect(args,job);
            if(ok) record(bit,0,args.serial);
            else fault(args,bit,job.stage,nullptr,job.device);
        }
        @catch(id e) { fault(args,bit,job.stage,e,job.device); }
    }

    void execute(const Frame& args)
    {
        if(args.serial<firstSerial(snapshot())) return;
        int requested=args.flags&Features;
        if(serial!=args.serial) { clearEffects(); serial=args.serial; }
        if(!(requested&Interpolation)) resetNext=true;
        if(!(requested&Temporal)) resetTemporal=true;
        // Temporal owns the scaled output and cannot share this event with other effects.
        if((requested&Temporal) && requested!=Temporal) { fault(args,Temporal,Parameters); return; }
        requested&=~(readState()>>8);
        if(!requested) return;
        const int supportedMask=__atomic_load_n(&capabilities,__ATOMIC_ACQUIRE);
        if(requested&~supportedMask) fault(args,requested&~supportedMask,NoDevice);
        requested&=supportedMask;
        if(!requested) return;
        // MetalFX and the optional blits make their own encoders. Never commit
        // or present Unity's command buffer here.
        metal.endEncoder();
        id<MTLCommandBuffer> cmd=metal.buffer();
        id<MTLDevice> device=metal.device();
        if(!device) { fault(args,requested,NoDevice);return; }
        if(!cmd)
        {
            // Unity has already filled the fallback images. Do not interpolate
            // across the gap, and allow two transient misses during activation.
            invalidateHistory();
            if(++missingBuffers>=3) fault(args,requested,NoBuffer,nullptr,device);
            return;
        }
        missingBuffers=0;
        Job job{device,cmd,Unexpected};
        if(requested&Temporal) run(args,job,Temporal,reconstruct);
        if(requested&Spatial) run(args,job,Spatial,upscale);
        // The caller prefilled scaled and middle, so an independent stage can still run.
        if(requested&Interpolation) run(args,job,Interpolation,generate);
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
            @catch(id e) { if(frame) fault(*frame,frame->flags&Features,Unexpected,e); }
            @finally { drop(frame); }
        }
    }
}

extern "C" void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* interfaces)
{
    registry=interfaces;
    logger=registry?registry->Get<IUnityLog>():nullptr;
    graphics=registry?registry->Get<IUnityGraphics>():nullptr;
    if(graphics) graphics->RegisterDeviceEventCallback(deviceEvent);
    deviceEvent(kUnityGfxDeviceEventInitialize);
}

extern "C" void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload()
{
    if(graphics) graphics->UnregisterDeviceEventCallback(deviceEvent);
    deviceEvent(kUnityGfxDeviceEventShutdown);
    logger=nullptr;
    graphics=nullptr;
    registry=nullptr;
}

extern "C" UNITY_INTERFACE_EXPORT int TBMetalCapabilities()
{
    return __atomic_load_n(&capabilities,__ATOMIC_ACQUIRE);
}
extern "C" UNITY_INTERFACE_EXPORT int TBMetalFrameSize() { return int(sizeof(Frame)); }
extern "C" UNITY_INTERFACE_EXPORT int TBMetalState() { return readState(); }
// Returns a single failure stage for one feature. Idle and encoded both return 0.
extern "C" UNITY_INTERFACE_EXPORT int TBMetalFault(int feature)
{
    if(feature!=Spatial && feature!=Temporal && feature!=Interpolation) return 0;
    const int value=code(snapshot(),feature);
    return value==Encoded?0:value;
}

// Copy a single feature's sanitized ASCII warning, excluding the NUL from
// the return count. No file I/O, allocation, or waiting for a render callback.
extern "C" UNITY_INTERFACE_EXPORT int TBMetalDetails(int feature,char* dst,int size)
{
    if(!dst || size<=0) return 0;
    dst[0]=0;
    if(size==1 || (feature!=Spatial && feature!=Temporal && feature!=Interpolation)) return 0;
    return detail(feature).read(feature,dst,size);
}

// Pass the first serial of the new presentation, before submitting any of its events.
extern "C" UNITY_INTERFACE_EXPORT void TBMetalRetry(int features,int firstSerial)
{
    retry(features,firstSerial);
}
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
    if(!f){ fault(*args,args->flags&Features,Payload);return nullptr; }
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
    @catch(id e)
    {
        fault(*args,args->flags&Features,Payload,e);
        drop(f);
        return nullptr;
    }
}

extern "C" UNITY_INTERFACE_EXPORT void TBMetalDiscard(void* payload)
{
    drop(static_cast<Frame*>(payload));
}
