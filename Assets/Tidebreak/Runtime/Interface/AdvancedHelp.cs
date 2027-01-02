namespace Tidebreak
{
    internal sealed partial class Deck
    {
        /// <summary>Describe one visible change or a practical trade-off in the current language.</summary>
        internal string Explain(Effect e,bool tip)
        {
            int level=options.Level(e);
            return e switch
            {
                Effect.Antialias when level==1=>tip
                    ?T("想让轮廓平滑又要保持高帧率时先试这档，适合日常竞速。","Start here for smoother outlines with a modest cost during everyday races.")
                    :T("每个像素检查两个位置，平滑艇翼和护栏边缘的小台阶。","Checks two points per pixel to smooth jagged edges on wings and rails."),
                Effect.Antialias when level==2=>tip
                    ?T("两次采样后仍能看见锯齿时可用，显存和带宽开销随之增加。","Try this if edges still look jagged at 2×. It uses more memory and bandwidth.")
                    :T("每个像素检查四个位置，斜线和细长的栏杆边缘更平顺。","Checks four points per pixel to smooth slanted edges and thin railings."),
                Effect.Antialias when level==3=>tip
                    ?T("适合近看模型，显卡开销较大，竞速掉帧时降到四次采样。","Useful for inspecting a model. Step down to 4× if the extra cost slows a race.")
                    :T("每个像素检查八个位置，减少细小零件和远处斜边的锯齿。","Checks eight points per pixel to smooth tiny parts and distant diagonal edges."),
                Effect.Antialias when level==4=>tip
                    ?T("显卡性能有限时可先试这项，细小的纹路可能会稍微变软。","Try FXAA on a slower device. It is inexpensive but may soften fine textures.")
                    :T("在画好的图像中找到明暗反差大的边缘，快速抹平锯齿。","Finds strong contrast in the finished picture and quickly smooths jagged edges."),
                Effect.Antialias when level==5=>tip
                    ?T("觉得快速抗锯齿太糊时可试，远处细线在运动中仍可能闪动。","Try SMAA if FXAA looks soft. Distant wires can still shimmer when moving.")
                    :T("识别图像中线条的走向，再沿着边缘处理锯齿，保留细节。","Follows the shape of lines in each frame to smooth edges while preserving detail."),
                Effect.Antialias when level==6=>tip
                    ?T("适合行驶时细线闪动，也能配合插帧。转弯有拖影可改用 SMAA。","Use TAA with frame generation to steady fine lines. Try SMAA if turns leave trails.")
                    :T("参考前几帧和物体移动方向，减少远处栏杆和细线的闪动。","Uses earlier frames and motion to reduce shimmer on distant rails and thin lines."),
                Effect.Antialias when level==7=>tip
                    ?T("绘制像素增至原来的 2.25 倍。可配插帧或空间超分，显卡开销较大。","SSAA draws 2.25 times as many pixels. It works with frame generation and MetalFX Spatial.")
                    :T("把场景宽高各放大到一点五倍绘制，再缩回屏幕大小来平滑细节。","Draws the scene at 1.5 times the width and height, then shrinks it to smooth details."),
                Effect.Upscale when level==1=>tip
                    ?T("想减轻显卡负担又担心拖影时可试，细线可能仍有闪动。","Try this to save work without temporal trails. Thin lines can still shimmer.")
                    :T("只用当前一帧的画面放大并锐化边缘，不需要参考之前的图像。","FSR 1 enlarges the current frame and sharpens edges without using earlier frames."),
                Effect.Upscale when level==2=>tip
                    ?T("想让远处细节更稳定时可试，快速转向时留意艇尾有无拖影。","Try STP for steadier distant detail. Check the stern for trails during fast turns.")
                    :T("结合之前画面的细节和移动方向，补出较小图像里缺少的像素。","STP combines motion and earlier frames to fill in detail when enlarging the image."),
                Effect.Upscale when level==3=>tip
                    ?T("高分屏跑不满帧时值得试，注意水花和细线附近是否出现残影。","Try it on a high resolution screen. Watch for trails around spray and fine lines.")
                    :T("利用前几帧和物体移动信息，从较低分辨率重建清楚的边缘。","FSR 2 uses motion and earlier frames to rebuild edges from a smaller image."),
                Effect.Upscale when level==4=>tip
                    ?T("在支持的显卡上适合提高高分屏帧率，快速水花可能损失细节。","Try DLSS for higher frame rates on a supported GPU. Fast spray may lose detail.")
                    :T("让显卡用人工智能结合多帧信息，把较小的图像补成屏幕大小。","DLSS uses AI and several frames to rebuild a full size view from a smaller image."),
                Effect.Upscale when level==5=>tip
                    ?T("帧率已经够高时用来改善轮廓，若想降低渲染负担可改用超分。","Choose DLAA for cleaner edges when speed is good. Use DLSS to save rendering work.")
                    :T("按屏幕原始分辨率绘制，再利用多帧信息和人工智能平滑边缘。","DLAA uses AI and earlier frames to smooth edges at native resolution."),
                Effect.Upscale when level==6=>tip
                    ?T("需兼容 Mac 和 macOS 13 以上。可配插帧，配 SSAA 时接近全尺寸绘制。","Needs a compatible Mac with macOS 13 or later. SSAA brings rendering near native size.")
                    :T("MetalFX 空间超分只放大当前帧，适合想减少高速转弯拖影的玩家。","MetalFX Spatial Upscaling uses only the current frame to avoid trails during sharp turns."),
                Effect.Upscale when level==7=>tip
                    ?T("需兼容的 Mac 和 macOS 13 以上。时域超分接管抗锯齿，暂停插帧。卡顿时调低时域输出。","Requires macOS 13 and a supported Mac. It replaces AA and pauses frame generation. For speed, lower MFX Output.")
                    :T("MetalFX 时域超分参考前几帧和移动方向，减少远处细线闪动。","MetalFX Temporal Upscaling uses motion and earlier frames to steady distant lines."),
                Effect.FrameGeneration=>tip
                    ?T("需设备支持及 macOS 26 或更高版本，操作反馈可能慢一帧。","Requires a supported Mac with macOS 26 or later. Controls may feel one frame slower.")
                    :T("在两张真实画面之间补出一帧，让高速移动更连贯，比赛速度不变。","Adds a frame between two rendered views for smoother motion at the same race speed."),
                Effect.Soft when level==1=>tip
                    ?T("适合日常竞速，阴影柔和程度比较均匀，开销也较容易控制。","Choose PCF for everyday racing. It keeps softness fairly even at a modest cost.")
                    :T("取阴影边缘附近几个点的明暗平均值，减轻投影轮廓的锯齿。","PCF averages nearby shadow samples to soften jagged edges on cast shadows."),
                Effect.Soft when level==2=>tip
                    ?T("近看桥梁和艇翼时更自然，需要多算几次阴影，掉帧时换低档。","Try PCSS near bridges and wings. Switch to PCF if the extra work slows the race.")
                    :T("按遮挡物离表面的距离改变柔和程度，近处影子实，远处影子虚。","PCSS keeps shadows sharp near contact and softens them farther from the object."),
                Effect.Tone when level==1=>tip
                    ?T("想看涂装本色时先用这档，观察白色条纹和亮漆能否分开。","Start here to judge paint colours. Check that white stripes still stand out.")
                    :T("用较自然的明暗过渡压住过亮的反光，尽量保留原来的色彩。","Neutral softens intense highlights while keeping paint and water colours familiar."),
                Effect.Tone when level==2=>tip
                    ?T("逆光和夕阳回放适合这档，若暗部太深或颜色变化明显可换自然。","Try ACES for sunsets. Switch to Neutral if shadows deepen or colours shift too far.")
                    :T("用电影常见的明暗曲线压低强光，拉开亮部和暗部的层次。","ACES uses a film style curve to soften bright light and deepen contrast."),
                Effect.Occlusion when level==1=>tip
                    ?T("想让艇身更有层次又要保持帧率时先选这档，阴影效果较轻。","Start here for depth at a modest cost. The shading is subtle in close views.")
                    :T("少量查看周围像素的远近，让相邻零件间的缝隙稍微变暗。","Light SSAO checks nearby depth to darken narrow gaps between adjoining parts."),
                Effect.Occlusion when level==2=>tip
                    ?T("低档暗部显得零散时可调高，留意近处艇身和建筑边缘。","Use this if shading looks patchy on low. Check nearby hulls and building edges.")
                    :T("从更多方向查看画面中物体的远近，让接缝和角落的暗部更连贯。","Medium SSAO checks depth in more directions for smoother shading around joints."),
                Effect.Occlusion when level==3=>tip
                    ?T("适合仔细观察艇身和建筑，暗边太重或帧率偏低时可降一档。","Use it for close views of hulls and buildings. Lower it if edges look too dark.")
                    :T("沿多个方向寻找挡住环境光的表面，让较深的凹处更有立体感。","Checks how much of the view is blocked in each direction to shade deeper recesses."),
                Effect.Target when level==6=>tip
                    ?T("高刷屏需要更强的显卡，若清晰度经常下降可选较低的固定目标。","Fast displays need more power. Pick a lower fixed goal if detail often drops.")
                    :T("让自动清晰度跟着屏幕刷新率设定目标，尽量让每次刷新都有新画面。","Uses the screen refresh rate as the frame rate goal for dynamic scaling."),
                Effect.Antialias=>tip
                    ?T("远处栏杆闪动时先开低档，若转弯时边缘拖影可换一种方式。","Start low if rails shimmer. Try a different mode if turns leave trails.")
                    :T("平滑艇翼、护栏和远处细线的边缘，减少行驶时的闪动。","Smooths wing edges, railings and thin lines that shimmer at speed."),
                Effect.Upscale=>tip
                    ?T("屏幕很大且帧率偏低时试用，留意细线和快速移动的艇尾。","Try this at high resolutions. Watch thin lines and fast moving sterns for artifacts.")
                    :T("先画较小的场景，再补足屏幕像素，让高分屏更容易跑满帧。","Builds a full screen image from a smaller scene to reduce work at high resolutions."),
                Effect.Scale when GraphicsSupport.Upscale(options)==7=>tip
                    ?T("自动按画质档位控制像素数。选 100% 可恢复全屏精度。比例越低，远景越柔和。","Auto uses your quality preset. Select 100% for native output. Lower values soften the distance.")
                    :T("设置时域超分重建的画面大小，最高为屏幕原始尺寸。仪表和文字保持清晰。","Sets the size MetalFX Temporal reconstructs, up to the screen size. Gauges and text stay sharp."),
                Effect.Scale=>tip
                    ?T("画面模糊时先调回原始比例，帧率不足时再小步降低。","Return to native scale for a soft image. Lower it in small steps to gain speed.")
                    :T("改变绘制场景用的像素数量，影响远处路标和艇身线条的清晰度。","Changes how many pixels draw the scene, affecting distant signs and hull lines."),
                Effect.NativeHud=>tip
                    ?T("降低场景比例后优先保留，方便高速时快速看清数字。","Keep this on at lower render scales so numbers stay easy to read at speed.")
                    :T("让速度、计时和路线提示按照屏幕分辨率绘制，保持文字清楚。","Draws speed, timing and route cues at screen resolution to keep the text crisp."),
                Effect.Adaptive=>tip
                    ?T("进城或多人同屏时掉帧可开启，拍照对比建议固定比例。","Use this for crowded races or city sections. Lock the scale for photo comparisons.")
                    :T("根据近期帧率自动调整场景清晰度，让复杂路段的速度更稳定。","Adjusts scene resolution as frame times change to smooth out busy sections."),
                Effect.Target=>tip
                    ?T("先选设备能长期保持的帧率，画面经常变糊就适当降低目标。","Choose a rate your device can sustain. Lower the target if the scene often looks soft.")
                    :T("设定自动调整清晰度时希望保持的帧率，目标越高清晰度让步越多。","Sets the frame rate that dynamic scaling aims for, trading detail for speed."),
                Effect.Reflection=>tip
                    ?T("近水视角和机库最明显，多人竞速掉帧时可先降低这项。","Best near the water or in the hangar. Lower it first if a crowded start slows down.")
                    :T("在水面映出沿岸建筑、桥梁和艇身，档位越高倒影越清楚。","Shows bridges, shoreline buildings and boats in the water. Higher levels sharpen them."),
                Effect.Cadence=>tip
                    ?T("直道较多时可加大间隔，转弯时倒影跳动就缩短间隔。","Use longer gaps on straights. Shorten them if reflections jump during a turn.")
                    :T("决定水面倒影隔多少帧更新一次，间隔越长倒影越跟不上转向。","Spaces out reflection updates. Longer gaps make reflected objects lag behind turns."),
                Effect.Sky=>tip
                    ?T("喜欢开阔海景时保留，想让远处路标更醒目可尝试关闭。","Keep it for open sea views. Turn it off if you prefer a clearer backdrop for signs.")
                    :T("在远处天空加入高空云层，让地平线上方有更丰富的层次。","Adds a layer of high clouds to give the sky more depth above the horizon."),
                Effect.Weather=>tip
                    ?T("初次游玩建议跟随赛道，练习路线时可以选晴天看得更远。","Use the course setting for a first run. Choose sun for clear views while learning.")
                    :T("改变赛道的天气和天色，让同一段海岸呈现晴雨等不同面貌。","Changes course weather and sky conditions, from bright sunshine to rain and fog."),
                Effect.Light=>tip
                    ?T("艇身看起来过平时优先开启，便于分辨弧面和机械结构。","Turn this on if the hull looks flat, especially to bring out curves and moving parts.")
                    :T("让艇体受光面、背光面和靠近水面的部分呈现不同的明暗。","Separates sunlit and shaded panels and adds reflected light near the water."),
                Effect.Shadows=>tip
                    ?T("近处影子出现方块时可提高，建筑密集的赛道建议先试中档。","Raise it for blocky nearby shadows. Start in the middle on dense city courses.")
                    :T("改变桥下、艇翼和建筑投影的细致程度，减少边缘的锯齿。","Controls the definition of shadows cast by bridges, wings and shoreline buildings."),
                Effect.Cascades=>tip
                    ?T("从船头一直看到远桥时可多分几段，低视角竞速通常少些就够。","Use more bands for long views toward bridges. A low chase camera often needs fewer.")
                    :T("把视野按距离分段绘制阴影，让近处细节和远景更容易兼顾。","Splits shadows into distance bands to balance nearby detail against distant coverage."),
                Effect.Range=>tip
                    ?T("远处桥下过亮时先试远景阴影。拉长实时距离会降低近处精度。","Try far shadows for a bright bridge ahead. A longer live range can blur nearby edges.")
                    :T("控制实时阴影离镜头能有多远。远处建筑还可以使用远景阴影。","Sets how far live shadows reach from the camera. Far shadows can cover scenery beyond that."),
                Effect.Soft=>tip
                    ?T("强光场景适合轻度柔化，细小零件的影子变淡时可降低。","A little softness works in bright sun. Reduce it if small parts lose their shadows.")
                    :T("让阴影边缘由明到暗逐渐过渡，减轻翼面和桥下的生硬轮廓。","Softens the boundary between light and shade around wings and under bridges."),
                Effect.Contact=>tip
                    ?T("近看艇翼连接处时值得开，远景竞速看不出差别可关掉。","Useful for close views of wing joints. Skip it for distant racing cameras.")
                    :T("补出零件相接和贴近表面的细小阴影，让物体更有贴合感。","Adds a narrow shadow where parts meet or pass close to another surface."),
                Effect.FarShadows=>tip
                    ?T("港口日落时效果明显。建议同时开启静态阴影缓存。","Most visible in ports at sunset. Keep the shadow cache on to save work.")
                    :T("让远处桥梁和建筑在岸边和海面投下影子。移动的艇仍用实时阴影。","Extends bridge and building shadows over distant shores and water. Boats use live shadows."),
                Effect.ShadowCache=>tip
                    ?T("建议开启。关掉后每帧用较低精度重画，可能降低帧率。","Leave it on. Redrawing at lower detail every frame can still reduce frame rate.")
                    :T("保存固定景物的阴影，在远景和倒影中重复使用，减少显卡每帧的工作。","Saves shadows from fixed scenery for use in distant views and reflections across frames."),
                Effect.MirrorShadows=>tip
                    ?T("在显示中开启海面倒影后可用。只看倒影时可单独关掉远景阴影。","Enable reflections under Display. You can use this even with far shadows off.")
                    :T("让水中的桥底和码头倒影也有明暗变化，使用固定景物的阴影。","Shades reflections under bridges and along docks using shadows from fixed scenery."),
                Effect.ShadowBlend=>tip
                    ?T("高速穿桥或接近港口时建议开启，能减少阴影突然变化。","Use it on fast approaches to bridges and docks to make shadow changes less abrupt.")
                    :T("让不同距离的阴影在交界处逐渐过渡，减轻海面和岸边的分界线。","Blends shadow bands where they meet to hide visible seams across water and shore."),
                Effect.Occlusion=>tip
                    ?T("细节看不清可从低档试起，暗处发黑或边缘有黑圈时降低。","Try a low level for flat surfaces. Reduce it if dark halos form around edges.")
                    :T("压暗缝隙、凹处和物体相接的角落，突出艇身与建筑层次。","Darkens recesses and tight corners to give hull details and buildings more depth."),
                Effect.Indirect=>tip
                    ?T("桥下和港口近景变化最明显，转向时颜色不稳可降低或关闭。","Most visible under bridges and in ports. Turn it down if colours shift during turns.")
                    :T("把附近表面反射的光色带到暗部，让背光处也带有周围的颜色。","Carries light from nearby surfaces into shaded areas, adding a hint of their colour."),
                Effect.SSR=>tip
                    ?T("适合近景和慢速观察，屏幕边缘的倒影容易断开时可降低。","Good for slow close views. Reduce it if reflections break up near the screen edges.")
                    :T("利用当前画面里的景物补充反射，让亮面能映出附近细节。","Uses objects visible in the frame to add local reflections to shiny surfaces."),
                Effect.Probe=>tip
                    ?T("绕艇看涂装时效果明显，追求稳定帧率时可先用低档。","Useful when orbiting a livery in the hangar. Start low for a steady frame rate.")
                    :T("从周围环境取样，为艇身和光滑表面补上视野之外的反光。","Samples the surroundings so polished surfaces can reflect scenery outside the frame."),
                Effect.Waves=>tip
                    ?T("低机位贴水行驶时建议开启，远处水面闪动可适当降低。","Use this near the waterline. Lower it if the distant surface starts to shimmer.")
                    :T("让海面出现大小不同的波纹，随视角变化打散天空和岸边的倒影。","Layers small ripples over the sea, breaking up reflections of the sky and shore."),
                Effect.Caustics=>tip
                    ?T("晴天近岸最能看到效果，深水或夜间赛道可优先降低。","Most visible near a sunny shore. Reduce it on deep water or night courses.")
                    :T("在浅水里添上阳光穿过水波后汇成的亮纹，让水底更有动感。","Adds shifting patterns of sunlight on the seabed beneath shallow water."),
                Effect.Transparency=>tip
                    ?T("想看清浅滩和码头边缘可开，喜欢纯净的海面色块可关闭。","Turn it on for shoals and dock edges. Turn it off for a more solid sea colour.")
                    :T("让浅处能看见水下的颜色和轮廓，并随水深逐渐变得不透明。","Reveals colour and shapes below shallow water, fading them as the water deepens."),
                Effect.Refraction=>tip
                    ?T("慢速靠岸时适合开启，快速转向时觉得画面晃动可关闭。","Try it near shore at low speed. Switch it off if fast turns feel too wavy.")
                    :T("水面起伏时弯曲水下景物的轮廓，让浅水里的物体看起来在晃动。","Bends the outlines of submerged objects as waves pass over shallow water."),
                Effect.Foam=>tip
                    ?T("海面层次不足时可以调高，白色太多影响看路线时降低。","Raise it to define the waves. Reduce it if whitecaps make the route hard to read.")
                    :T("在较陡的波峰生成白色细沫，帮助看清海面起伏和风浪方向。","Adds pale foam along steep wave crests to show the shape and direction of swells."),
                Effect.ShoreFoam=>tip
                    ?T("沿岸弯道较多时可帮助看清边界，开阔海面影响较小。","Useful for spotting boundaries on coastal bends. Less noticeable on open water.")
                    :T("在岸边、桥墩和海水相接的位置增加一圈随水起伏的白沫。","Adds moving foam where waves meet the shore, bridge piers and other solid edges."),
                Effect.OceanFFT=>tip
                    ?T("宽阔海景和斜阳下容易看出差别，帧率紧张时可先关掉。","Best in open water and low sunlight. Turn it off first if frame time is tight.")
                    :T("把多个方向和大小的细浪叠在一起，打破远近海面的重复纹路。","Combines fine waves of different sizes and directions to break up repeating patterns."),
                Effect.WaterInteraction=>tip
                    ?T("多人近距离并行时可开启，长直道独自竞速时可降低。","Try this when racing side by side. Reduce it on long solo straights.")
                    :T("让艇身经过和落水的位置泛起局部波纹，把航迹留在水面上。","Adds local ripples where a boat passes or lands, leaving a moving trace on the water."),
                Effect.Wake=>tip
                    ?T("跟随视角和回放建议保留，前方艇多且遮住水面时可降低。","Keep it for chase views and replays. Lower it if other boats obscure the water.")
                    :T("控制艇尾向外散开的水沫和航迹，让转弯后走过的路线更清楚。","Shapes the spreading trail of churned water that follows the boat through turns."),
                Effect.Mist=>tip
                    ?T("逆光时容易看出水雾，多艇起步时视线受影响就调低。","Mist stands out in backlight. Reduce it for a clearer view at crowded starts.")
                    :T("在浪花上方加入轻薄水雾，让水面和空中的飞溅过渡更自然。","Adds a light haze above breaking spray to soften the transition from water to air."),
                Effect.Droplets=>tip
                    ?T("近看落水和转向时值得调高，画面显得杂乱时先降低。","Raise it to see landings and turns up close. Lower it if the view gets busy.")
                    :T("控制从艇侧和艇尾飞出的细小水滴，让近处的飞溅更有层次。","Controls individual drops thrown from the sides and stern for more detailed spray."),
                Effect.SprayCurtain=>tip
                    ?T("喜欢弯道回放时可调高，贴身超越容易挡视线时调低。","Raise it for replays of tight turns. Reduce it for a clear view during close passes.")
                    :T("转弯时在艇侧带起扇形水幕，显示艇身压入水面的方向和力度。","Fans spray out beside the hull during turns to show where it pushes into the sea."),
                Effect.GpuSpray=>tip
                    ?T("显卡有余量时再开启，多艇同时落水卡顿就关掉此项。","Try it with spare graphics capacity. Switch it off if group landings cause stutter.")
                    :T("让显卡处理额外的飞溅粒子，丰富艇尾和落水瞬间的水滴。","Uses the graphics processor for extra particles around the stern and on landing."),
                Effect.LensDrops=>tip
                    ?T("想要更强的临场感可开，计时赛需要看清每个弯心时可关。","Turn it on for a sense of spray. Switch it off for a clear view of every apex.")
                    :T("让飞溅的水珠短暂贴在镜头上，随行驶滑动并逐渐消退。","Places short lived spray on the camera lens, with droplets sliding away as you race."),
                Effect.GlassDrops=>tip
                    ?T("常用座舱视角时可开，水珠和镜头挂水叠在一起太多可关一项。","Try it in cockpit view. If spray feels too dense, use either glass or lens drops.")
                    :T("把水珠留在座舱玻璃的曲面上，随气流移动，正前方较少。","Places beads on the curved cockpit glass, with fewer drops directly ahead."),
                Effect.Wet=>tip
                    ?T("近看涂装可调高，竞速时用低档就能保留湿润的反光。","Raise it for close views of paintwork. Low still keeps the wet sheen while racing.")
                    :T("艇身接触海水后变得光亮，水珠沿甲板向后移动再慢慢干去。","Brightens wet hull panels and lets beads travel along the deck before drying."),
                Effect.Hull=>tip
                    ?T("机库看细节建议中档以上，远处看比赛可降低几何细节。","Use medium or higher in the hangar. Lower it for a more distant racing camera.")
                    :T("增加进气口、仪表和喷口等近处零件，并让连杆跟随翼面运动。","Adds intake, gauge and nozzle detail, with linkages that follow the moving flaps."),
                Effect.Finish=>tip
                    ?T("转动艇身看漆面时适合调高，远景下可少算一些细小纹路。","Raise it when rotating a livery in the hangar. Fine grain matters less at a distance.")
                    :T("让金属、碳纤和漆面各自呈现不同的纹路、光泽与反射。","Gives metal, woven carbon and paint distinct textures, gloss and reflections."),
                Effect.Wear=>tip
                    ?T("想在艇身看到碰撞痕迹时开启，只改变外观，不会降低艇速。","Turn it on for visible signs of contact. The marks have no effect on boat speed.")
                    :T("碰撞会在艇侧留下擦痕、掉漆和浅凹痕，重碰后出现侧边玻璃裂纹。","Shows scrapes, paint chips and dents after impacts, plus cracks near the glass edge."),
                Effect.Smoke=>tip
                    ?T("喜欢碰撞反馈时可开，近距离追逐时烟雾挡住艇尾可关闭。","Turn it on for impact feedback. Switch it off if smoke hides the stern in close races.")
                    :T("碰撞后让受影响一侧的喷口短暂冒烟，烟雾随艇速向后散开。","Adds a short puff of smoke from the affected side after impact, trailing with speed."),
                Effect.Heat=>tip
                    ?T("从后方观察推进器时更明显，喜欢清晰稳定的画面可关闭。","Most visible from behind the engines. Turn it off for a steadier, sharper view.")
                    :T("加速时让喷口后方的空气轻微扭曲，表现高温气流的变化。","Adds a slight shimmer behind the nozzles to suggest hot air during a boost."),
                Effect.Motion=>tip
                    ?T("低帧率时可少量开启，追求清楚路标或容易头晕时建议关闭。","Try a low level at low frame rates. Disable it for sharp signs or if motion feels uneasy.")
                    :T("把高速移动的物体或转向时的景色略微拉开，增强速度感。","Blurs fast movement and passing scenery in turns to give a stronger sense of speed."),
                Effect.Depth=>tip
                    ?T("机库和回放适合突出艇身，竞速要提前看弯道时建议关闭。","Use it to frame a boat in the hangar or replay. Turn it off to read bends ahead.")
                    :T("让焦点附近的景物保持清晰，柔化前后景，把注意力引向主体。","Keeps the subject in focus and softens objects in front of or behind it."),
                Effect.Flare=>tip
                    ?T("喜欢迎着夕阳行驶的光感时可开，亮斑干扰路标时调低。","Try it when racing into the sunset. Lower it if bright spots cover route markers.")
                    :T("强光进入镜头时出现小片亮斑和光晕，随观察方向改变位置。","Adds spots and halos around bright light, moving as the camera changes direction."),
                Effect.Clouds=>tip
                    ?T("开阔赛道和远景回放适合调高，想节省显卡负担可用低档。","Raise it for open skies and wide replay shots. Use low to save graphics time.")
                    :T("让云层呈现厚度和明暗变化，从不同角度能看到云体的起伏。","Gives clouds volume and varied shading, so their shape changes with the view."),
                Effect.CloudShadow=>tip
                    ?T("晴天长直道能看到光影掠过，想保持亮度平稳时可调低。","Try it on long sunny straights. Lower it for more consistent brightness.")
                    :T("让云层在海面和岸边投下缓慢移动的明暗变化，打破均匀亮度。","Casts slowly moving patches of cloud shade over the sea and shore."),
                Effect.Scattering=>tip
                    ?T("早晚的逆光景色更容易看出差别，想让天色简洁可用低档。","Look for it at sunrise and sunset. A low level keeps the sky simpler.")
                    :T("模拟阳光穿过空气后的色彩变化，让天空和地平线自然过渡。","Varies sky colour as light passes through the air, softening the horizon."),
                Effect.Beams=>tip
                    ?T("拍逆光画面时适合开启，光束影响前方路线判断时降低。","Use it for backlit shots. Reduce it if the shafts make the route harder to follow.")
                    :T("阳光穿过云层或被景物挡住时，在空气中显出成束的亮光。","Shows shafts of sunlight where clouds or scenery partially block the sun."),
                Effect.Fog=>tip
                    ?T("追求远景层次可开低档，陌生路线需要更远视野时少用。","A little fog adds depth. Use less when learning a route and looking far ahead.")
                    :T("让远处海岸和建筑渐渐融入雾色，拉开近处与远处的距离感。","Blends distant coasts and buildings into mist to separate near and far scenery."),
                Effect.Rain=>tip
                    ?T("雨天想增强临场感可调高，细线太多影响看弯时可降低。","Raise it for a stronger sense of rain. Reduce it if streaks obscure bends.")
                    :T("在艇身周围加入近处可见的雨丝，表现雨天行驶时的风向和速度。","Adds visible rain streaks near the boat to convey wind and speed in wet weather."),
                Effect.Lightning=>tip
                    ?T("喜欢雷雨气氛时再开，对闪光敏感或想保持亮度稳定时建议关闭。","Use it for storm atmosphere. Keep it off if flashes bother you or you prefer steady light.")
                    :T("在雷雨天气中短暂照亮天空和周围景物，表现闪电带来的亮度变化。","Briefly lights up the sky and surroundings during storms to suggest lightning."),
                Effect.Exposure=>tip
                    ?T("经常穿过桥下时可开，画面忽明忽暗或拍对比图时建议关闭。","Useful under bridges. Turn it off for comparison shots or if brightness keeps shifting.")
                    :T("根据周围明暗逐渐调整画面亮度，模拟进出阴影时的视觉适应。","Gradually adjusts brightness as the view moves between bright and shaded areas."),
                Effect.Bloom=>tip
                    ?T("夜景可用中档，若亮部连成一片或读数不清就降低。","Try medium at night. Lower it if bright areas merge or cover small details.")
                    :T("让灯光和强烈反光向周围柔和散开，突出夜晚的灯带和喷口。","Spreads bright highlights into a soft glow around lights and engine nozzles."),
                Effect.Grade=>tip
                    ?T("喜欢统一的画面风格可开启，对比不同涂装本色时建议降低。","Use it for a consistent look. Reduce it when comparing original livery colours.")
                    :T("调整整体色彩和明暗关系，让天空、海面和涂装有统一的色调。","Balances colours and contrast across the sky, water and hull paint."),
                Effect.Tone=>tip
                    ?T("反光太白时试试不同模式，观察海面高光和暗处能否同时看清。","Try another mode if highlights wash out. Check the sunlit sea and shaded hull together.")
                    :T("把很亮和很暗的部分调整到屏幕可显示的范围，保留亮部细节。","Fits bright and dark areas into the display range while preserving highlights."),
                Effect.Fringe=>tip
                    ?T("适合少量用于风格化回放，想让护栏和细线清楚时建议关闭。","Use a little for stylised replays. Turn it off for crisp railings and thin lines.")
                    :T("在画面边缘给高反差线条加上轻微彩边，模拟镜头的色差。","Adds slight colour separation along contrasting edges near the corners of the image."),
                Effect.Grain=>tip
                    ?T("拍照或回放喜欢胶片质感时少量使用，追求干净画面可关闭。","Use sparingly for a film look in photos or replays. Disable it for a clean image.")
                    :T("在天空、海面和暗部加上细微颗粒，模拟胶片的画面质感。","Adds fine grain to bright and dark areas for a subtle film texture."),
                Effect.Vignette=>tip
                    ?T("适合突出画面中心，近距离并排时需要留意两侧就调低。","Use it to draw focus to the centre. Lower it when watching boats on either side.")
                    :T("让画面四角比中心稍暗，把视线自然引向前方路线和艇身。","Darkens the corners slightly to draw attention to the boat and route ahead."),
                Effect.Distort=>tip
                    ?T("大视野回放可少量使用，判断弯道距离或容易头晕时建议关闭。","Use lightly for wide replay shots. Turn it off to judge turns or avoid discomfort.")
                    :T("让靠近画面边缘的直线略微弯曲，模拟广角镜头的空间变化。","Curves lines near the frame edges to give a wide angle lens effect."),
                Effect.Sharpen=>tip
                    ?T("降低渲染比例后可少量开启，边缘出现白线或闪动时就调低。","Try a little after reducing render scale. Lower it if you see bright halos or shimmer.")
                    :T("加强相邻细节之间的明暗差，让轮廓和细小纹路显得更清楚。","Increases contrast along fine details to bring out outlines and surface texture."),
                _=>tip
                    ?T("想重新按画质统一设置时使用，之前逐项选好的档位会被清除。","Use this to return to the preset. Your individual choices will be cleared.")
                    :T("清除七个分组的手动设置，所有单项重新跟随当前画质。","Clears manual choices across all seven groups and restores the current preset.")
            };
        }
    }
}
