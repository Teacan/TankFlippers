#!/bin/bash
# The voice chat's sound without Unity (docs/VOICE.md): Tools/voice/bench.sh codec|clean|train name... for wav files in Tools/out/voice (48 kHz, mono, 16 bit).
# Tools/voice/bench.sh samples = makes speech samples with the voices that Windows has (into files, plays nothing). Needs dotnet, and ffmpeg for the samples.
cd "$(dirname "$0")"; HERE="$PWD"; OUT="$HERE/../out/voice"; SRC="$HERE/../../Assets/TankFlippers/Scripts/Runtime/Core/VoiceChat"
mkdir -p "$OUT"; MODE=${1:-samples}; shift
if [ "$MODE" = samples ]; then
    cd "$OUT"; powershell -NoProfile -ExecutionPolicy Bypass -File "$HERE/speak.ps1" "$(cygpath -w "$OUT")"
    for i in 0 1; do
        ffmpeg -loglevel error -y -i sp$i.wav -af "asetrate=30000,aresample=48000,atempo=1.6" -ac 1 low$i.wav
        ffmpeg -loglevel error -y -i sp$i.wav -af "asetrate=72000,aresample=48000,atempo=0.67" -ac 1 high$i.wav
    done
    exit
fi
T=""; [ "$MODE" = train ] && T=VOICE_TRAIN
{
    echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net'"$(dotnet --version | cut -d. -f1)"'.0</TargetFramework><LangVersion>9</LangVersion><Optimize>true</Optimize>'
    echo "<DefineConstants>$T</DefineConstants><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup>"
    echo "<Compile Include=\"$(cygpath -m "$HERE/Bench.cs")\" />"
    for f in "$SRC"/VoiceDsp.cs "$SRC"/VoiceCodec.cs "$SRC"/VoiceTables.cs "$SRC"/VoiceClean.cs; do [ -f "$f" ] && echo "<Compile Include=\"$(cygpath -m "$f")\" />"; done
    echo '</ItemGroup></Project>'
} > "$OUT/bench.csproj"
dotnet build "$OUT/bench.csproj" -c Release -o "$OUT/bin" --nologo -v q 2>&1 | grep -E "error" | sort -u | head
dotnet "$(cygpath -w "$OUT/bin/bench.dll")" "$MODE" "$(cygpath -w "$OUT")" "$@"
