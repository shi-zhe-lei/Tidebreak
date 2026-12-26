"""Render the original Tidebreak score and effects to deterministic PCM. Requires numpy."""
import math
from pathlib import Path
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Resources/Radio"
SR = 32_000
PI = np.pi
TAU = 2 * PI
RNG = np.random.default_rng(7021)


def time(length):
    return np.arange(round(length * SR), dtype=np.float64) / SR


def pitch(note):
    return 440 * 2 ** ((note - 69) / 12)


def wind(t, low=200, high=5000, shape=1.6):
    """Periodic coloured noise: an inverse FFT avoids a click at the engine loop seam."""
    f = np.fft.rfftfreq(t.size, 1 / SR)
    spec = np.exp(1j * RNG.uniform(-PI, PI, len(f)))
    spec *= np.minimum(f / low, 1) ** shape * np.minimum(high / np.maximum(f, 1), 1) ** shape
    result = np.fft.irfft(spec, n=len(t))
    return result / result.std()


def env(t, attack, release, decay=0):
    return np.minimum(1, t/attack) * np.minimum(1, (t[-1]-t)/release) * np.exp(-t*decay)


def wavefile(name, audio, peak=.88):
    if audio.ndim == 1:
        audio = audio[:, None]
    raw = np.clip(audio * (peak/max(.001, np.max(np.abs(audio)))), -1, 1)
    with wave.open(str(ROOT / (name+".wav")), "wb") as out:
        out.setparams((audio.shape[1], 2, SR, 0, 'NONE', 'not compressed'))
        out.writeframes((raw*32760).round().astype('<i2').tobytes())


def resonator(t, freq, ratios, speed, bright=.5):
    return sum(np.sin(t*freq*TAU*r) * (bright**i) * np.exp(-t*speed*(1+.32*i))
               for i, r in enumerate(ratios)) * env(t,.001,.06)


def tone(freq, length, end=None, shape=.25, attack=.004):
    t = time(length)
    p = TAU * t * (freq+(0 if end is None else .5*(end-freq)*t/length))
    return (np.sin(p)+shape*np.sin(2*p)+shape*.34*np.sin(3*p))*env(t,attack,length*.65,1/length)


def group(length, items):
    samples = np.zeros_like(time(length))
    for start, sound in items:
        at = round(start * SR)
        count = min(len(sound),len(samples)-at)
        samples[at:at+count] += sound[:count]
    return samples


def effects():
    """Distinct listening-passage objects, UI intervals, motor harmonics and water transients."""
    t = time(1.1)
    cup = resonator(t, 921, [1,1.52,2.74,4.09,6.1], 5.6, .65)
    cup += .15*wind(t,2000,9000)*np.exp(-t*210)
    hammer = resonator(t,183,[1,1.47,2.35,4.29,5.04,9.11],10.7,.85)
    hammer += .66*wind(t,241,7000)*np.exp(-t*67)
    click = resonator(t, 710, [1,2.1,3.7], 80)+wind(t,670,6000)*.44*np.exp(-t*114)
    wavefile("Cup",cup)
    wavefile("Clue0",group(1.8, [(0,cup),(.42,cup*.86)]))
    wavefile("Clue1",group(2.2, [(0,hammer),(.31,hammer*.87),(.93,hammer)]))
    wavefile("Clue2",group(.4, [(0,click),(.112,click*.68)]))
    wavefile("Click",tone(684,.077,429))
    wavefile("Tick",tone(575,.167))
    wavefile("Start",tone(1150,.51))
    wavefile("Gate",group(.53,[(0,tone(830,.29)),(.058,tone(1244,.37)*.79)]))
    wavefile("Perfect",group(.84,[(i*.064,tone(pitch(n),.48)*(.95**i)) for i,n in enumerate((76,81,85))]))
    wavefile("Finish",group(2.45,[(d,tone(pitch(n),l,shape=.55)*.67) for d,n,l in
                                   [(0,57,.62),(0,69,.35),(.15,76,.38),(.31,80,.55),(.47,81,1.6),(.47,64,1.4),(.47,69,1.8)]]))
    t = time(1.3)
    spray = .5*wind(t,1700,7300)+.44*wind(t,230,3200)
    wavefile("Boost",(spray*.32+np.sin(TAU*(115*t+230*t*t))*.39)*env(t,.032,.7,1.82))
    wavefile("Jump",(spray*.39+np.sin(TAU*(140*t+430*t*t))*.12)*env(t,.057,.63,4))
    wavefile("Splash",(spray+.6*wind(t,116,590))*env(t,.012,.28,4.1))
    wavefile("Impact",(wind(t,145,1362)*.76+np.sin(TAU*(78*t+.9*(1-np.exp(-50*t)))))*env(t,.002,.17,9))
    t=time(3)
    p=TAU*82*t+.065*np.sin(TAU*4*t)+.07*np.sin(TAU*7*t)
    engine=(np.sin(p)*.6+np.sin(p*2)*.46+np.sin(p*3)*.15+np.sin(p*5)*.06)
    wavefile("Engine",engine+.13*wind(t,68,355)+.17*np.sin(TAU*247*t))
    t=time(6)
    foam=wind(t,550,5300)*.54+wind(t,94,673)*.5
    wavefile("Wash",foam*(.74+.17*np.sin(TAU*t*4/6)+.08*np.cos(TAU*t*9/6)))
    surf=wind(t,80,619)*.63+wind(t,1120,5210)*.33
    wavefile("Coast",surf*(.67+.19*np.sin(TAU*t/6)+.11*np.cos(TAU*t*3/6)))


def instrument(key, length, sound):
    t=time(length)
    freq=pitch(key)
    p=t*TAU*freq
    if sound=="bass":
        x=np.sin(p)+.43*np.sin(p*2)+.27*np.sin(p*3)+.2*np.sin(p*4)*np.exp(-t*15)
        return np.tanh(1.5*x)*env(t,.004,.052,1)
    if sound=="pad":
        theta=.49*np.sin(2*PI*t*.72+freq*.14)
        x=(np.sin(p*.997+theta)+np.sin(p*1.003-theta)+np.sin(p*2)*.4+np.sin(p*3.001)*.18)
        return x*env(t,.171,.29,.22)
    if sound=="steel":
        # A quick inharmonic clang that falls back into the pitched body.
        x=np.sin(p+.9*np.sin(p*2.014)*np.exp(-t*15))+.22*np.sin(p*3.87)*np.exp(-t*5)
        return x*env(t,.003,.081,2.1)
    if sound=="reed":
        v=.106*np.sin(t*TAU*5.13)*np.minimum(1,t*5)
        x=np.sin(p+v)+.29*np.sin(2*p+v*2)+.1*np.sin(3*p)*np.exp(-t*7)
        return x*env(t,.043,.16,.69)
    if sound=="glass":
        x=np.sin(p)+.31*np.sin(p*2.01)+.24*np.sin(p*3.97)*np.exp(-t*6)
        return x*env(t,.004,.23,3.5)
    if sound=="pulse":
        x=sum(np.sin(p*k+k*.9*np.sin(8*t)*.14)/k for k in range(1,7))
        return np.tanh(x*1.23)*env(t,.008,.065,1.38)
    if sound=="pluck":
        x=np.sin(p+1.1*np.sin(p*2)*np.exp(-t*11))+.4*np.sin(p*2)+.13*np.sin(p*3)
        return x*env(t,.005,.15,6.4)
    v=.19*np.sin(t*TAU*4.96)*np.minimum(1,t*3)
    x=np.sin(p+v+.65*np.sin(p)*np.exp(-t*4))+.38*np.sin(2*p*.998)+.16*np.sin(3*p*1.002)
    return x*env(t,.016,.139,1.95)


def section(index, bpm, root, chords, phrase):
    """32-bar form. Alternate the melody with a response in the upper register."""
    menu=index==0
    voice={4:"steel",5:"reed",6:"pulse"}.get(index,"lead")
    arp={4:(0,1,2,3,1,0,2,1),5:(3,2,1,0,2,1,3,1),6:(0,2,0,3,0,2,1,3)}
    beat=60/bpm
    bars=16 if menu else 32
    n=round(bars*4*beat*SR)
    base=np.zeros((n,2))
    kit=np.zeros_like(base)
    echo=np.zeros_like(base)

    def put(dest, start, sound, level, pan=0):
        i=int(round(start*beat*SR))%n
        v=sound[:,None]*level*np.sqrt([1-pan,1+pan])
        a=min(n-i,len(v))
        dest[i:i+a]+=v[:a]
        if a<len(v):
            dest[:len(v)-a]+=v[a:]

    t=time(.53)
    kick=np.sin(TAU*(51*t+2.18*(1-np.exp(-t*58))))*env(t,.0007,.12,9.6)
    kick+=wind(t,3600,9000)*.18*np.exp(-t*321)
    t=time(.38)
    snare=(wind(t,1452,7710)*.42+.5*np.sin(TAU*190*t)*np.exp(-t*17))*env(t,.002,.11,15)
    clap=sum(np.roll(snare,int(delay*SR))*.41 for delay in (0,.009,.019))
    hat=wind(t,7450,11200)*env(t,.001,.09,55)
    openhat=wind(t,7300,11400)*env(t,.002,.11,18)
    for bar in range(bars):
        start=bar*4
        chord=chords[bar%len(chords)]
        keys=[root+v for v in chord]
        reduced=not menu and 16<=bar<20
        for k,note in enumerate(keys):
            put(base,start,instrument(note+12,beat*4.52,"pad"),.061,(k%2-.5)*1.15)
        for i in range(8):
            a=arp.get(index,(0,1,2,1,3,2,1,2))[i]
            note=keys[a]+24+(12 if bar%4==3 and i==7 else 0)
            when=start+i*.5
            if i%2 or menu or reduced or index==6 or index==5 and bar%4==3:
                bell=index==5
                put(echo,when,instrument(note,.84 if bell else .49,"glass" if bell else "pluck"),
                    .103 if menu else .055 if index==6 else .073,math.sin(i)*.58)
        if not reduced:
            for i in range(4):
                offset=start+i
                if index==4 and i==2:
                    put(kit,offset+.25,kick,.74)
                elif index==5 and i in (1,3):
                    if i==3: put(kit,offset-.25,kick,.51)
                elif not menu or i in (0,2):
                    put(kit,offset,kick,.51 if menu else .82)
                if i%2: put(kit,offset,clap,.375 if menu else .5,.06)
                put(kit,offset+.5,openhat,.078 if menu else .095,-.22)
                if not menu:
                    put(kit,offset+.25,hat,.042,.33)
                    put(kit,offset+.75,hat,.054,.38)
            if bar%8==7:
                for j in range(3): put(kit,start+3.25+.25*j,snare,.15+.053*j,j*.26-.32)
        bass=[(0,1.31,0),(1.5,1.2,0),(3,.76,7)] if menu or reduced else [
            (.02,.68,0),(.78,.52,0),(1.5,.41,12),(2.02,.59,0),(2.75,.43,0),(3.5,.47,7)]
        if not reduced:
            if index==4: bass=[(0,.74,0),(.75,.52,7),(1.5,.62,0),(2.25,.74,0),(3.25,.46,12),(3.75,.23,7)]
            if index==5: bass=[(0,1.41,0),(1.5,.45,7),(2,1.55,0),(3.5,.49,12)]
            if index==6: bass=[(j/2,.42,12 if j in (1,3,6) else 0) for j in range(8)]
        for at,length,plus in bass:
            put(base,start+at,instrument(keys[0]+plus,beat*length,"bass"),.24 if menu else .32)
        if menu or 4<=bar<16 or bar>=20:
            for at,note,length in phrase[bar%len(phrase)]:
                lead=root+24+note
                put(echo,start+at,instrument(lead,beat*length,voice),.184 if menu else .204,.06)
                if not menu and bar>=24:
                    put(echo,start+at,instrument(lead+12,beat*length,"pluck"),.074,-.38)
        if not menu and bar%8==7:
            t=time(beat*2)
            put(kit,start+2,wind(t,1720,9400)*env(t,beat*2,.074),.075)
    delay=round(beat*.75*SR)
    base+=echo+np.roll(echo[:,::-1],delay,axis=0)*.31+np.roll(echo,delay*2,axis=0)*.145
    for d,weight in [(0.07,.088),(.118,.054),(.178,.045),(.232,.04),(.315,.033)]:
        base+=np.roll(echo[:,::-1],int(SR*d),axis=0)*weight
    # A short transient dip reserves headroom for each downbeat.
    phase=(np.arange(n)%(beat*SR))/SR
    envelope=1-(.29 if menu else .58)*np.exp(-phase*15)
    wavefile("Station"+str(index),np.tanh(1.47*(kit+base*envelope[:,None])))
    print("Station",index,"duration",round(n/SR,2),"seconds")

if __name__=="__main__":
    ROOT.mkdir(parents=True,exist_ok=True)
    effects()
    # Dock, noon, strait and polar night share the two short notes of the cup call.
    section(0,96,38,[(0,7,11,16),(4,11,14,19),(-3,4,7,14),(2,9,12,19)],[
        [(0,11,.48),(.75,11,.51),(2,9,1.5)],[(.5,7,1.22),(2,4,.72),(3,2,.84)],
        [(0,4,1.3),(1.5,7,.7),(2.5,11,1.44)],[(1,9,1.4),(3,4,.81)]])
    section(1,128,41,[(0,7,11,16),(2,9,12,16),(4,11,14,19),(-3,4,7,14)],[
        [(.25,11,.44),(1,11,.52),(2,16,.92),(3,14,.73)],
        [(0,12,1.25),(1.75,9,.65),(2.75,7,.41),(3.5,9,.43)],
        [(0,11,1.1),(1.5,7,.41),(2,4,.87),(3,2,.57)],
        [(.5,4,.84),(1.5,7,.47),(2,9,1.75)]])
    section(2,136,38,[(0,7,10,15),(-4,3,7,12),(-2,5,10,14),(3,10,14,19)],[
        [(0,12,.46),(.75,12,.38),(1.5,10,.39),(2,7,1.68)],
        [(.5,3,.66),(1.25,7,.45),(2,10,.74),(3.25,12,.59)],
        [(.25,14,1.2),(2,12,.41),(2.75,10,1.09)],
        [(0,7,.77),(1.5,5,.76),(2.5,3,.5),(3.5,5,.38)]])
    section(3,120,40,[(0,7,10,14),(5,12,16,19),(3,10,14,17),(-2,5,9,14)],[
        [(0,14,.67),(.75,14,.57),(2.5,10,1.44)],[(.5,9,2.11),(3,7,.73)],
        [(0,10,1.1),(1.5,7,1.04),(3,5,.88)],[(.5,2,.89),(1.75,5,.63),(2.5,7,1.24)]])
    # A staggered crane rhythm, a falling interlock of bells, then a pulsing night train.
    section(4,126,39,[(0,7,10,14),(-2,5,9,12),(3,10,14,19),(-5,2,5,12)],[
        [(0,7,.45),(.75,7,.38),(1.5,10,.6),(2.25,14,.65),(3.25,10,.51)],
        [(.5,9,.6),(1.25,5,.57),(2,2,1.72)],[(0,3,.47),(.75,7,.62),(2,14,.4),(2.75,15,1.08)],
        [(0,12,.67),(1,10,.64),(2.25,7,.72),(3.25,5,.47)]])
    section(5,118,43,[(0,7,12,16),(-5,2,7,11),(-3,4,7,14),(-7,0,4,9)],[
        [(0,16,1.21),(1.5,14,.44),(2,12,1.79)],[(.5,9,.58),(1.5,7,1.56),(3.25,4,.71)],
        [(.25,2,.62),(1,4,.71),(1.75,7,1.16),(3,9,.82)],[(0,7,1.84),(2.5,4,.65),(3.25,2,.58)],
        [(.25,16,.79),(1.25,14,.49),(2,12,.78),(3,7,.86)],[(0,11,1.2),(1.5,14,1.56),(3.5,11,.45)],
        [(0,9,1.2),(1.5,7,.68),(2.25,4,1.55)],[(0,2,.75),(1,4,.72),(2,7,1.8)]])
    section(6,144,37,[(0,7,10,15),(3,10,14,19),(-4,3,7,12),(-2,5,9,14)],[
        [(0,12,.37),(.5,12,.42),(1.25,15,.56),(2,19,.74),(3,15,.68)],
        [(.25,14,.55),(1,10,.45),(1.75,7,.63),(2.5,10,1.1)],
        [(0,8,.76),(1,7,.46),(1.75,3,.57),(2.5,8,.37),(3.25,12,.55)],
        [(0,14,.65),(1,12,.45),(1.5,10,.41),(2.25,9,.64),(3,5,.64)]])
