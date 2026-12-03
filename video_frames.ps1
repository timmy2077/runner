$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$outDir=Join-Path $PSScriptRoot 'video_qa'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
function Pump([int]$ms) {
  $timer=New-Object System.Windows.Threading.DispatcherTimer
  $timer.Interval=[TimeSpan]::FromMilliseconds($ms)
  $frame=New-Object System.Windows.Threading.DispatcherFrame
  $handler={ $frame.Continue=$false; $timer.Stop() }.GetNewClosure()
  $timer.Add_Tick($handler)
  $timer.Start()
  [System.Windows.Threading.Dispatcher]::PushFrame($frame)
}
$player=New-Object System.Windows.Media.MediaPlayer
$player.Volume=0
$player.Open([Uri]'C:\Users\chensiman\Downloads\豆包 (4).mp4')
$player.Play()
for($i=0;$i -lt 30 -and $player.NaturalVideoWidth -eq 0;$i++){Pump 200}
if($player.NaturalVideoWidth -eq 0){throw 'Video did not decode'}
$player.Pause()
$w=$player.NaturalVideoWidth
$h=$player.NaturalVideoHeight
$dur=$player.NaturalDuration.TimeSpan.TotalSeconds
Write-Output "Video: ${w}x${h}; duration=${dur}s"
$times=@(0,0.5,1,1.5,2,2.5,3,3.5,4,4.5,5,5.5,6,7,8,9,10)
$idx=0
foreach($t in $times){
 if($t -ge $dur){continue}
 $player.Position=[TimeSpan]::FromSeconds($t)
 $player.Play();Pump 180;$player.Pause();Pump 80
 $visual=New-Object System.Windows.Media.DrawingVisual
 $ctx=$visual.RenderOpen()
 $ctx.DrawVideo($player,(New-Object System.Windows.Rect(0,0,$w,$h)))
 $ctx.Close()
 $bitmap=New-Object System.Windows.Media.Imaging.RenderTargetBitmap($w,$h,96,96,[System.Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($visual)
 $encoder=New-Object System.Windows.Media.Imaging.PngBitmapEncoder
 $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $f=[IO.File]::Create((Join-Path $outDir ("frame-{0:D2}.png" -f $idx)))
 $encoder.Save($f);$f.Close()
 Write-Output "frame-$idx $t"
 $idx++
}
$player.Close()
@{width=$w;height=$h;duration=$dur;sampleTimes=@($times | Where-Object {$_ -lt $dur})}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $outDir 'metadata.json') -Encoding UTF8
