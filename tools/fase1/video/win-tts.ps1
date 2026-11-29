# Gera os audios da narracao com a voz local do Windows (SAPI), sem servico externo.
# Deve rodar no Windows PowerShell 5.1: o PowerShell 7 enxerga outro conjunto de vozes.
# Arquivo em ASCII de proposito: o 5.1 le scripts sem BOM com a pagina de codigo do sistema.
# O manifesto e um JSON em UTF-8: [{ "texto": "...", "arquivo": "C:\\...\\fala.wav" }]
param(
  [Parameter(Mandatory = $true)][string]$Manifesto,
  [string]$Voz = "Microsoft Maria Desktop",
  [int]$Ritmo = 1
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$falas = Get-Content -LiteralPath $Manifesto -Raw -Encoding UTF8 | ConvertFrom-Json
$sintetizador = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
  # Sem a voz pedida, para: uma voz em outro idioma estragaria a narracao sem avisar.
  $sintetizador.SelectVoice($Voz)
  $sintetizador.Rate = $Ritmo
  $formato = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050,
    [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
  foreach ($fala in $falas) {
    $sintetizador.SetOutputToWaveFile($fala.arquivo, $formato)
    $sintetizador.Speak($fala.texto)
    $sintetizador.SetOutputToNull()
  }
} finally {
  $sintetizador.Dispose()
}
