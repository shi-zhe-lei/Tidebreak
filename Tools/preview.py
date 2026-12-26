"""Mix the fixed-step gameplay capture with the in-game score. Requires numpy and FFmpeg."""
import argparse
import csv
from pathlib import Path
import subprocess
import tempfile
import wave
import numpy as np

SOUND = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Resources/Radio"
RATE = 32_000
FPS = 60


def read(name):
    with wave.open(str(SOUND / (name + ".wav")), "rb") as w:
        if w.getframerate() != RATE or w.getsampwidth() != 2:
            raise ValueError("Unexpected PCM format")
        result = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float32)
        return result.reshape(-1, w.getnchannels()) / 32768


def soundtrack(events, dest):
    """Use actual speed, altitude, boost and race cues to drive the engine and spray buses."""
    duration = len(events) // FPS
    extras = duration == 14
    voyage = events[0]["view"] == "Race"
    inspection = extras and not any(row["view"] == "Replay" for row in events)
    t = np.arange(RATE * duration) / RATE

    def mix(field):
        values = [float(row[field]) for row in events]
        return np.interp(t, np.arange(len(values)) / FPS, values)

    def fade(start, end):
        return np.clip((t-start) / (end-start), 0, 1)

    if voyage:
        active = fade(0, .16)
        bed = fade(0, .14) * (1-fade(29.2, 30))
        music = read("Station6")[RATE*10:RATE*10+len(t)] * (bed*.74)[:,None]
    elif inspection:
        active = fade(11.27, 11.48)
        bed = fade(0, .21) * (1-fade(13.38, 14))
        music = read("Station4")[RATE*8:RATE*8+len(t)] * (bed*.72)[:,None]
    elif extras:
        active = fade(6.34, 6.64) * (1-fade(12.55, 13.14))
        bed = fade(0, .32) * (1-fade(13, 13.95))
        music = read("Station0")[:len(t)] * (bed*.78)[:,None]
    else:
        active = fade(3.69, 4.02) * (1-fade(25.98, 26.37))
        bed = fade(0, .28) * (1-fade(25.55, 26.58))
        music = read("Station1")[:len(t)] * (bed*.78)[:,None]
    room = read("Coast")
    music += room[np.arange(len(t)) % len(room)] * (.12+.23*fade(25.73,26.86))[:,None]
    speed, height, boost = mix("speed")/102, mix("height"), mix("boost")
    engine, spray = read("Engine"), read("Wash")
    phase = np.cumsum(.76 + 1.28 * speed + .22 * boost)
    revs = np.interp(phase % len(engine), np.arange(len(engine)), engine[:,0])
    music += (revs * active * (.058 + .104 * speed))[:, None]
    foam = (.28 * speed * active * np.exp(-height*.64))[:, None]
    music += foam * spray[np.arange(len(t)) % len(spray)]

    def cue(name, second, level):
        sound = read(name)
        first = round(RATE*second)
        n = min(len(sound), len(music)-first)
        music[first:first+n] += sound[:n]*level

    for row in events:
        sound = row["signal"]
        if not sound or sound in ("Miss", "Cup"):
            continue
        key = {"Air": "Perfect", "Vault": "Gate", "Skim": "Gate", "Ramp": "Jump",
               "Rail": "Impact", "Linked": "Perfect", "LastLap": "Gate"}.get(sound, sound)
        level = {"Perfect": .21, "Tick": .32, "Start": .36, "Gate": .25, "Boost": .31}.get(key, .43)
        cue(key, int(row["frame"]) / FPS, level)
    if not extras and not voyage:
        cue("Clue0", 27.16, .57)
    audio = np.tanh(music * 1.33) * (1-fade(duration-.75,duration))[:,None]
    pcm = np.rint(audio * 31900).astype("<i2")
    with wave.open(str(dest), "wb") as w:
        w.setparams((2,2,RATE,0,'NONE','not compressed'))
        w.writeframes(pcm.tobytes())
    print("Peak", float(np.abs(audio).max()), "RMS", float(np.sqrt(np.mean(audio**2))))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--size", default="1920x1080")
    args = parser.parse_args()
    width,height = map(int,args.size.split("x"))
    frames = args.capture / "frames.rgb"
    with (args.capture / "cues.csv").open(encoding="utf-8-sig") as events:
        data = list(csv.DictReader(events))
    if len(data) not in (FPS*14,FPS*30) or frames.stat().st_size!=width*height*3*len(data):
        raise ValueError("Capture is incomplete or has a different resolution")
    with tempfile.TemporaryDirectory() as folder:
        track = Path(folder) / "mix.wav"
        soundtrack(data,track)
        command = [args.ffmpeg, "-hide_banner","-loglevel","warning","-nostdin","-n",
                   "-f","rawvideo","-pixel_format","rgb24","-video_size",args.size,
                   "-framerate",str(FPS),"-i",str(frames),"-i",str(track),
                   "-vf","vflip,scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p,"
                         f"fade=t=out:st={len(data)/FPS-.45:.2f}:d=0.45",
                   "-c:v","libx264","-preset","fast","-threads","4","-crf","16",
                   "-color_primaries","bt709","-color_trc","bt709","-colorspace","bt709",
                   "-c:a","aac","-b:a","192k","-movflags","+faststart","-shortest",
                   "-metadata","title=TIDEBREAK | 破潮","-metadata","artist=Tideline Team",str(args.out)]
        subprocess.run(command, check=True, creationflags=getattr(subprocess,"CREATE_NO_WINDOW",0))


if __name__ == "__main__":
    main()
