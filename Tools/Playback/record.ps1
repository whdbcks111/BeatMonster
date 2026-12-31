[CmdletBinding()]
param(
    [string]$Map = 'FirstSteps',
    [double]$FromBeat = 0,
    [double]$ToBeat = [double]::PositiveInfinity,
    [string]$Video,
    [string]$Ffmpeg = $env:BM_FFMPEG,
    [string]$Unity,
    [string]$Project = (Join-Path $PSScriptRoot '..\..')
)

$ErrorActionPreference = 'Stop'
$invariant = [Globalization.CultureInfo]::InvariantCulture
$Project = (Resolve-Path -LiteralPath $Project).Path
if (-not (Test-Path -LiteralPath "$Project\Assets\Editor\BeatMonsterCapture.cs")) {
    throw "$Project 안에서 BeatMonsterCapture.cs를 찾지 못했습니다."
}
if (-not $Unity) {
    $line = Get-Content -LiteralPath "$Project\ProjectSettings\ProjectVersion.txt" -TotalCount 1
    $version = ($line -split '\s+')[-1]
    $Unity = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (-not $Ffmpeg) {
    $Ffmpeg = (Get-Command 'ffmpeg.exe' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    if (-not $Ffmpeg) { throw 'FFmpeg가 없습니다. -Ffmpeg로 ffmpeg.exe 경로를 지정하세요.' }
}
$Unity = (Resolve-Path -LiteralPath $Unity).Path
$Ffmpeg = (Resolve-Path -LiteralPath $Ffmpeg).Path
if (-not ($FromBeat -ge -4 -and $ToBeat -ge 0 -and $ToBeat -gt $FromBeat)) {
    throw '시작 박은 -4 이상, 끝 박은 0 이상으로 입력하세요. 끝 박이 시작 박보다 커야 합니다.'
}
if ($Map -match '^[A-Za-z0-9_-]+$') {
    $Map = '$Chapters/' + $Map
} elseif (-not $Map.StartsWith('$')) {
    $Map = (Resolve-Path -LiteralPath $Map).Path
}
if (-not $Video) {
    $Video = Join-Path $Project ('Build\Replays\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.mp4')
}
$Video = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Video)
if ([IO.Path]::GetExtension($Video) -ine '.mp4' -or (Test-Path -LiteralPath $Video)) {
    throw "새 MP4 파일 경로를 지정하세요. $Video"
}
$log = $Video + '.log'
if (Test-Path -LiteralPath $log) { throw "같은 이름의 로그가 있습니다. $log" }
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Video))
$values = @(
    '-batchmode', '-force-d3d11', '-projectPath', $Project, '-logFile', $log,
    '-executeMethod', 'BeatMonsterCapture.Run', '-bmMap', $Map,
    '-bmFfmpeg', $Ffmpeg, '-bmOut', $Video
)
if ($PSBoundParameters.ContainsKey('FromBeat')) { $values += @('-bmFrom', $FromBeat.ToString('R', $invariant)) }
if (-not [double]::IsInfinity($ToBeat)) { $values += @('-bmTo', $ToBeat.ToString('R', $invariant)) }
# 공백이 있는 맵 경로도 한 인자로 넘긴다.
$arguments = ($values | ForEach-Object {
    if ($_.Contains('"')) { throw '인자에 큰따옴표를 넣을 수 없습니다.' }
    '"' + $_ + '"'
}) -join ' '
Write-Output "녹화 로그  $log"
$process = Start-Process -FilePath $Unity -WindowStyle Hidden -ArgumentList $arguments -Wait -PassThru
if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $Video -PathType Leaf)) {
    throw "녹화를 마치지 못했습니다. Unity 종료 코드 $($process.ExitCode). $log 파일을 확인하세요."
}
Get-Item -LiteralPath $Video
