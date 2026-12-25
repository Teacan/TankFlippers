"""Puts what `bench.sh train` prints into VoiceTables.cs:  Tools/voice/bench.sh train sp0 sp1 ... | python Tools/voice/learn.py"""
import os, re, sys
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/TankFlippers/Scripts/Runtime/Core/VoiceChat/VoiceTables.cs")
t = sys.stdin.read()
print("\n".join(l for l in t.splitlines() if "kbit" in l))
rows = [l.strip() for l in t.splitlines() if l.strip().startswith("{ {")]
loud = [l.split("LOUD ")[1] for l in t.splitlines() if l.startswith("LOUD")]
s = open(P, encoding="utf-8").read()
s = re.sub(r"(Learnt =\n        \{\n).*?(        \};)", lambda m: m.group(1) + "".join("            " + r + "\n" for r in rows) + m.group(2), s, flags=re.S)
for i in (0, 1):
    s = re.sub(r"Loud\[%d\] = Sum\(new\[\] \{.*?\}\);" % i, "Loud[%d] = Sum(new[] %s);" % (i, loud[i]), s)
s = re.sub(r"Kinds = \d+", "Kinds = %d" % len(rows), s)
open(P, "w", encoding="utf-8", newline="\n").write(s)
