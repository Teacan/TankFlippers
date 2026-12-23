import struct
def read(path):
    b=open(path,'rb').read(); assert b[:4]==b'FLhd',path
    fmt,n,ppq=struct.unpack('<hhh',b[8:14]); p=22; ev=[]
    while p<len(b):
        i=b[p]; p+=1
        if i<64: v=b[p]; p+=1
        elif i<128: v=struct.unpack('<H',b[p:p+2])[0]; p+=2
        elif i==172: v=b[p:p+3]; p+=3 # (odd one: three bytes)
        elif i<192: v=struct.unpack('<I',b[p:p+4])[0]; p+=4
        else:
            n2=0;s=0
            while True:
                c=b[p]; p+=1; n2|=(c&127)<<s; s+=7
                if not c&128: break
            v=b[p:p+n2]; p+=n2
        ev.append((i,v))
    return (fmt,n,ppq),ev
def write(path,hdr,ev):
    o=bytearray()
    for i,v in ev:
        o.append(i)
        if i<64: o.append(v&255)
        elif i<128: o+=struct.pack('<H',v&0xffff)
        elif i<192: o+=v if isinstance(v,bytes) else struct.pack('<I',v&0xffffffff)
        else:
            n=len(v)
            while True:
                c=n&127; n>>=7; o.append(c|(128 if n else 0))
                if not n: break
            o+=v
    open(path,'wb').write(b'FLhd'+struct.pack('<Ihhh',6,*hdr)+b'FLdt'+struct.pack('<I',len(o))+bytes(o))
def show(v,n=40):
    if not isinstance(v,(bytes,bytearray)): return str(v)
    try:
        u=v.decode('utf-16le').rstrip('\0')
        if len(v)%2==0 and u and all(31<ord(c)<0x250 for c in u): return f'[{len(v)}] "{u}"'
    except: pass
    try:
        u=v.decode('ascii').rstrip('\0')
        if u and u.isprintable(): return f'[{len(v)}] a"{u}"'
    except: pass
    return f'[{len(v)}] '+v[:n].hex()
