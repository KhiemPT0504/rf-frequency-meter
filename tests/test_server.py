"""Local test server; simulated data only. No third-party packages."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json, time, sys
class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        if self.path != '/api/measurement':
            self.send_error(404); return
        frame = dict(sequence=int(time.monotonic()*2), gate_us=1000000, pcnt=62500, remainder=3, divider=16, source='demo')
        body = b'{bad' if '--invalid' in sys.argv else json.dumps(frame).encode()
        self.send_response(200); self.send_header('Content-Type','application/json'); self.end_headers(); self.wfile.write(body)
if __name__ == '__main__':
    print('Demo server port 8080. Use http://<PC-LAN-IP>:8080/api/measurement')
    ThreadingHTTPServer(('0.0.0.0',8080),Handler).serve_forever()
