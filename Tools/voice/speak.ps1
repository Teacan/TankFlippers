param($dir)
Add-Type -AssemblyName System.Speech
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$f = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(48000,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)
$en = "Hey, can you hand me the sponge? This tank is a complete mess. Six thick thistle sticks. She sells sea shells by the sea shore. Peter Piper picked a peck of pickled peppers. Watch out, the fish is loose again! Okay, I will fill the bucket, you take the net."
$de = "Hey, gibst du mir mal den Schwamm? Das Becken ist ja komplett verdreckt. Zwischen zwei Zwetschgenzweigen sitzen zwei zwitschernde Schwalben. Pass auf, der Fisch ist schon wieder draussen! Ich hole den Eimer, du nimmst das Netz."
$i = 0
foreach ($v in $s.GetInstalledVoices()) { if (-not $v.Enabled) { continue }
  $n = $v.VoiceInfo.Name; $s.SelectVoice($n); $t = if ($v.VoiceInfo.Culture.Name -like 'de*') { $de } else { $en }
  $s.SetOutputToWaveFile("$dir\sp$i.wav", $f); $s.Speak($t); $s.SetOutputToNull(); "$i $n $($v.VoiceInfo.Culture)"; $i++ }
$s.Dispose()
