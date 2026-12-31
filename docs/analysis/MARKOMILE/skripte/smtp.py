import socketserver,sys,os,time,itertools
D=sys.argv[1]; n=itertools.count(1)
class H(socketserver.StreamRequestHandler):
    def w(s,t): s.wfile.write((t+"\r\n").encode())
    def handle(s):
        s.w("220 local"); 
        while True:
            l=s.rfile.readline()
            if not l: return
            c=l.decode(errors='replace').strip().upper()
            if c.startswith("DATA"):
                s.w("354 go"); b=[]
                while True:
                    x=s.rfile.readline()
                    if x in(b".\r\n",b""): break
                    b.append(x)
                open(os.path.join(D,f"{time.time():.3f}-{next(n)}.eml"),"wb").write(b"".join(b)); s.w("250 ok")
            elif c.startswith("QUIT"): s.w("221 bye"); return
            else: s.w("250 ok")
socketserver.ThreadingTCPServer.allow_reuse_address=True
socketserver.ThreadingTCPServer(("127.0.0.1",1125),H).serve_forever()
