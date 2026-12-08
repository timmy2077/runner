param([Parameter(Mandatory=$true)][string]$PythonPath)
$ErrorActionPreference='Stop'
$renderRoot=Split-Path -Parent $PSScriptRoot
$renderOutput=Join-Path $renderRoot 'outputs/render-portability'
$renderQa=Join-Path $renderRoot 'Logs/JourneyValidation/RenderPortabilityQA'
& $PythonPath (Join-Path $PSScriptRoot 'Prepare-RenderPortability.py')
if($LASTEXITCODE -ne 0){throw 'Source-only snapshot preparation failed'}
if(Test-Path (Join-Path $renderQa 'Library')){throw 'Unexpected copied Library'}
$env:JOURNEY_RENDER_PORTABILITY_OUTPUT=$renderOutput
$renderArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$renderQa+'"'),'-executeMethod','RenderPortabilityValidation.Run',
    '-logFile',('"'+(Join-Path $renderOutput 'unity-validation.log')+'"'))
$renderProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $renderArgs -WindowStyle Hidden -PassThru
$renderProcess.Id | Set-Content (Join-Path $renderOutput 'unity.pid')
"Fresh repository import started; no Library or project PackageCache copied. PID $($renderProcess.Id)"
