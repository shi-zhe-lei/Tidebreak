"""Exercise the real preview and exit plug-ins on a loopback WebKitGTK MiniBrowser with WebGL 2."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import subprocess
import sys
import threading

RUNTIME = Path(__file__).resolve().parents[1] / "Assets/Tidebreak/Runtime"
TOKEN = b"abcdef0123456789abcdef0123456789"


def test_page():
    """Keep the document loading while the engine sends both landscape and portrait frames."""
    plugins = "\n".join((RUNTIME / name).read_text(encoding="utf-8")
                        for name in ("MobilePreview.jslib", "Departure.jslib"))
    return ("""<!doctype html><meta name="referrer" content="strict-origin">
<canvas id="game"></canvas><script>
const Module={canvas:document.querySelector('canvas')}, LibraryManager={library:{}};
const UTF8ToString=x=>x, mergeInto=Object.assign;
""" + plugins + """
const api=LibraryManager.library, token='abcdef0123456789abcdef0123456789';
const game=Module.canvas, gl=game.getContext('webgl2',{preserveDrawingBuffer:true});
const bye=token+'|012345|bye|0|';
api.TideArmLeave(location.origin+'/mobile',bye);
let index=0;
function next(){
  if(index===8){
    api.TideMobileStop();
    api.TideEndLeave(location.origin+'/mobile',bye,1);
    return;
  }
  game.width=index<4?960:540;
  game.height=index<4?540:960;
  gl.clearColor(.1*index,.6,.9,1);
  gl.clear(gl.COLOR_BUFFER_BIT);
  api.TideMobileFrame(token);
  index++;
  setTimeout(()=>requestAnimationFrame(next),350);
}
requestAnimationFrame(next);
</script><img src="/hold">""").encode()


def main():
    """Test the actual HTTP headers. JavaScript options alone cannot prove what WebKit sent."""
    if len(sys.argv) < 2:
        raise SystemExit("Pass a WebKitGTK MiniBrowser executable or launcher.")
    done = threading.Event()
    images = set()
    problems = []
    page = test_page()

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def reply(self, data, content_type="text/plain"):
            self.send_response(200)
            self.send_header("Content-Type", content_type)
            self.send_header("Content-Length", str(len(data)))
            self.send_header("Referrer-Policy", "strict-origin")
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(data)

        def do_GET(self):
            if self.path == "/?m":
                self.reply(page, "text/html")
            elif self.path == "/hold":
                done.wait(18)
                self.reply(b"x")
            else:
                self.send_error(404)

        def do_POST(self):
            length = self.headers.get("Content-Length", "")
            if (self.headers.get("Origin") != origin or self.headers.get("Transfer-Encoding") or
                    self.headers.get("Referer", origin + "/") != origin + "/" or
                    not length.isdigit() or not 1 <= int(length) <= 131_104):
                problems.append("Expected same Origin, no query in Referer and a bounded Content-Length")
                self.send_error(400)
                return
            data = self.rfile.read(int(length))
            if self.path == "/frame" and data.startswith(TOKEN + b"\xff\xd8") and data.endswith(b"\xff\xd9"):
                images.add(data[32:])
            elif self.path == "/mobile" and data == TOKEN + b"|012345|bye|0|":
                done.set()
            else:
                problems.append("Unexpected POST")
            self.reply(b"")

    with ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server:
        origin = "http://127.0.0.1:" + str(server.server_port)
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            subprocess.run([*sys.argv[1:], "--exit-after-load", origin + "/?m"], timeout=35, check=True)
        finally:
            server.shutdown()
    if problems or len(images) < 5 or not done.is_set():
        raise AssertionError((problems[:2], len(images), done.is_set()))
    print(f"WebKit received {len(images)} distinct JPEGs and a departure, with same-origin headers.")


if __name__ == "__main__":
    main()
