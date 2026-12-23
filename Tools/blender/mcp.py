"""Tiny MCP client: starts the Blender MCP server (stdio), which talks to the headless Blender on port 9896 (start.sh), and calls one tool.
   python mcp.py list | python mcp.py run file.py [file2.py ...] | python mcp.py call tool '{json}'"""
import json,os,subprocess,sys,time
EXE=os.environ.get("BLENDER_MCP_EXE","blender-mcp")  # the "blender-mcp" server (pip install blender-mcp), BLENDER_MCP_EXE if it is not on the PATH
env=dict(os.environ,BLENDER_MCP_PORT="9896",PYTHONDONTWRITEBYTECODE="1",PYTHONIOENCODING="utf-8")
p=subprocess.Popen([EXE],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,env=env)
n=0
def rpc(m,params=None,note=False):
    global n
    d={"jsonrpc":"2.0","method":m,"params":params or {}}
    if not note: n+=1; d["id"]=n
    p.stdin.write((json.dumps(d)+"\n").encode()); p.stdin.flush()
    if note: return
    while True:
        l=p.stdout.readline()
        if not l: raise SystemExit("server closed")
        r=json.loads(l)
        if r.get("id")==n: return r
rpc("initialize",{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"tf-client","version":"1"}})
rpc("notifications/initialized",note=True)
def show(r):
    if "error" in r: print("ERROR",r["error"]); return 1
    for c in r["result"].get("content",[]):
        if c["type"]=="text": print(c["text"][:12000])
        else: print("<",c["type"],">")
    return 1 if r["result"].get("isError") else 0
rc=0
if sys.argv[1]=="list":
    for t in rpc("tools/list")["result"]["tools"]: print(t["name"],list(t["inputSchema"].get("properties",{}).keys()))
elif sys.argv[1]=="run":
    here=os.path.dirname(os.path.abspath(__file__)); code="TF_TOOLS=%r\n"%here+"\n".join(open(f,encoding="utf-8").read() for f in sys.argv[2:])
    t=time.time(); rc=show(rpc("tools/call",{"name":"execute_blender_code","arguments":{"code":code}})); print("[%.1fs]"%(time.time()-t))
else:
    rc=show(rpc("tools/call",{"name":sys.argv[2],"arguments":json.loads(sys.argv[3]) if len(sys.argv)>3 else {}}))
p.stdin.close(); p.terminate(); sys.exit(rc)
