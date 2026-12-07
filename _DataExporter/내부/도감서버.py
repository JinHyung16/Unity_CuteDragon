import http.server
import json
import os
import socketserver
import sys
import urllib.parse

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import 도감굽기 as bake

PORT = int(os.environ.get('DEX_PORT', 7788))
CAP_DIR = os.path.join(bake.PROJECT, 'Library', 'AugmentDex')
NO_UNITY = '유니티 없이 읽기만 하는 서버라 장면 다시 찍기는 유니티를 켜야 한다'
STATUS = {'running': False, 'done': 0, 'total': 0, 'current': '', 'message': NO_UNITY}


def safe(root, rel):
    full = os.path.abspath(os.path.join(root, rel.replace('/', os.sep)))
    return full if full.startswith(os.path.abspath(root)) else None


class Handler(http.server.BaseHTTPRequestHandler):
    def reply(self, code, ctype, body):
        self.send_response(code)
        self.send_header('Content-Type', ctype)
        self.send_header('Cache-Control', 'no-store')
        self.send_header('Access-Control-Allow-Origin', '*')
        self.send_header('Access-Control-Allow-Methods', 'GET, POST, OPTIONS')
        self.send_header('Access-Control-Allow-Headers', 'Content-Type')
        self.send_header('Content-Length', str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def json(self, obj):
        self.reply(200, 'application/json; charset=utf-8', json.dumps(obj, ensure_ascii=False).encode('utf-8'))

    def file(self, path, ctype):
        if path and os.path.isfile(path):
            with open(path, 'rb') as f:
                self.reply(200, ctype, f.read())
        else:
            self.reply(404, 'text/plain; charset=utf-8', '없음'.encode('utf-8'))

    def do_OPTIONS(self):
        self.reply(204, 'text/plain', b'')

    def do_POST(self):
        p = urllib.parse.unquote(urllib.parse.urlparse(self.path).path)
        self.reply(503, 'application/json; charset=utf-8', json.dumps({'ok': False, 'message': NO_UNITY}, ensure_ascii=False).encode('utf-8'))

    def do_GET(self):
        p = urllib.parse.unquote(urllib.parse.urlparse(self.path).path)
        if p in ('/', '/index.html'):
            with open(bake.PAGE, encoding='utf-8') as f:
                tag, _ = bake.bake_tag()
                self.reply(200, 'text/html; charset=utf-8', bake.inject(f.read(), tag).encode('utf-8'))
        elif p.startswith('/db/'):
            self.file(safe(bake.GAMEDATA, p[4:]), 'application/json; charset=utf-8')
        elif p.startswith('/vault/'):
            self.file(safe(bake.VAULT, p[7:]), 'text/plain; charset=utf-8')
        elif p.startswith('/art/'):
            self.file(safe(bake.ART, p[5:]), 'image/png')
        elif p.startswith('/cap/'):
            self.file(safe(CAP_DIR, p[5:]), 'application/json' if p.endswith('.json') else 'image/jpeg')
        elif p == '/artlist':
            self.json(bake.art_files())
        elif p == '/mdlist':
            self.json(sorted(bake.md_files()))
        elif p == '/caps':
            caps = {}
            if os.path.isdir(CAP_DIR):
                for n in os.listdir(CAP_DIR):
                    if n.endswith('.json'):
                        with open(os.path.join(CAP_DIR, n), encoding='utf-8-sig') as f:
                            caps[n[:-5]] = json.load(f)
            self.json(caps)
        elif p == '/status':
            self.json(STATUS)
        else:
            self.reply(404, 'text/plain; charset=utf-8', '없음'.encode('utf-8'))

    def log_message(self, *args):
        pass


class Server(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True


if __name__ == '__main__':
    try:
        server = Server(('127.0.0.1', PORT), Handler)
    except OSError:
        print('7788 이 이미 열려 있다. 유니티나 다른 서버가 쓰는 중이라 그대로 쓴다')
        sys.exit(0)
    print('도감 서버 http://localhost:%d/ 보관함과 프로젝트 폴더를 열 때마다 읽는다' % PORT)
    server.serve_forever()
