# Usage: run from project root. Terrain (y0-159) from 2c51 aseprite, rows 160-239 kept from each target.
Add-Type -AssemblyName System.Drawing
. "$PSScriptRoot/Ase.ps1"
$root = (Get-Location).Path
$src  = Join-Path $root 'Assets/LDY/Sprites/tileset_stage1.aseprite'
$dir  = Join-Path $root 'Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects'
$tA   = Join-Path $dir 'tileset_stage1.aseprite'
$tB   = Join-Path $dir 'tileset_stage1.png'
$bk   = Join-Path $root '_incoming/tiles/backup'
New-Item -ItemType Directory -Force $bk | Out-Null

function Backup($p){ $n=Split-Path $p -Leaf; $stem=[IO.Path]::GetFileNameWithoutExtension($n); $ext=[IO.Path]::GetExtension($n)
  $dst=Join-Path $bk $n; $i=2; while(Test-Path $dst){ $dst=Join-Path $bk "${stem}_$i$ext"; $i++ }
  Copy-Item $p $dst; $mdst = "$dst.meta"; Copy-Item "$p.meta" $mdst; Write-Host "backup: $dst" }

$ase = Read-Ase $src
if($ase.W -ne 160 -or $ase.H -ne 240 -or $ase.Layers -ne 1){ throw "source structure unexpected" }

# original bottoms
$oldA = Read-Ase $tA
if($oldA.Layers -ne 1 -or $oldA.Frames -ne 1){ throw "A structure unexpected" }
$bmpOld=[System.Drawing.Bitmap]::new($tB)
if($bmpOld.Width -ne 160 -or $bmpOld.Height -ne 240){ throw "B size unexpected" }
$oldBpx = New-Object 'byte[]' (160*240*4)
for($y=0;$y -lt 240;$y++){for($x=0;$x -lt 160;$x++){ $c=$bmpOld.GetPixel($x,$y); $o=($y*160+$x)*4; $oldBpx[$o]=$c.R;$oldBpx[$o+1]=$c.G;$oldBpx[$o+2]=$c.B;$oldBpx[$o+3]=$c.A }}
$bmpOld.Dispose()

Backup $tA; Backup $tB

function Build($srcPx,$bottomPx){ $t=New-Object 'byte[]' (160*240*4)
  [Array]::Copy($srcPx,0,$t,0,160*160*4); [Array]::Copy($bottomPx,160*160*4,$t,160*160*4,160*80*4); return ,$t }
$targetA = Build $ase.Px $oldA.Px
$targetB = Build $ase.Px $oldBpx

# --- B: PNG
$bm=New-Object System.Drawing.Bitmap(160,240,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
for($y=0;$y -lt 240;$y++){for($x=0;$x -lt 160;$x++){ $o=($y*160+$x)*4; $bm.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($targetB[$o+3],$targetB[$o],$targetB[$o+1],$targetB[$o+2])) }}
$tmp=Join-Path $root '_incoming/tiles/_tmp_B.png'; $bm.Save($tmp,[System.Drawing.Imaging.ImageFormat]::Png); $bm.Dispose()
[IO.File]::WriteAllBytes($tB,[IO.File]::ReadAllBytes($tmp)); Remove-Item $tmp

# --- A: aseprite, replace cel pixel data only
$b=[IO.File]::ReadAllBytes($tA)
$fp=128; $cp=$fp+16; $celStart=$null
for($i=0;$i -lt 4;$i++){ $sz=[BitConverter]::ToUInt32($b,$cp); $t=[BitConverter]::ToUInt16($b,$cp+4); if($t -eq 0x2005){$celStart=$cp; $celSz=$sz}; $cp+=$sz }
if($celStart -ne ($b.Length-$celSz)){ throw "cel is not last chunk" }
# zlib encode
$ms=New-Object IO.MemoryStream
$ds=New-Object IO.Compression.DeflateStream($ms,[IO.Compression.CompressionLevel]::Optimal,$true); $ds.Write($targetA,0,$targetA.Length); $ds.Close()
$def=$ms.ToArray()
$a1=1;$a2=0; foreach($v in $targetA){ $a1=($a1+$v)%65521; $a2=($a2+$a1)%65521 }
$adler=[uint32](($a2 -shl 16) -bor $a1)
$z=New-Object IO.MemoryStream; $z.WriteByte(0x78); $z.WriteByte(0x9C); $z.Write($def,0,$def.Length)
$z.Write(@([byte](($adler -shr 24) -band 255),[byte](($adler -shr 16) -band 255),[byte](($adler -shr 8) -band 255),[byte]($adler -band 255)),0,4)
$zb=$z.ToArray()
$newCelSz=26+$zb.Length
$out=New-Object IO.MemoryStream
$out.Write($b,0,$celStart)                       # header+frame hdr+chunks 0-2 verbatim
$hdr=New-Object 'byte[]' 26; [Array]::Copy($b,$celStart,$hdr,0,26)
[Array]::Copy([BitConverter]::GetBytes([uint32]$newCelSz),0,$hdr,0,4)
$out.Write($hdr,0,26); $out.Write($zb,0,$zb.Length)
$nb=$out.ToArray()
[Array]::Copy([BitConverter]::GetBytes([uint32]$nb.Length),0,$nb,0,4)                          # file size
$oldFrame=[BitConverter]::ToUInt32($b,$fp); [Array]::Copy([BitConverter]::GetBytes([uint32]($oldFrame-$celSz+$newCelSz)),0,$nb,$fp,4) # frame bytes
[IO.File]::WriteAllBytes($tA,$nb)

# --- verify
$rA=Read-Ase $tA
$bad=0; for($i=0;$i -lt $targetA.Length;$i+=4){ if($rA.Px[$i+3] -eq 0 -and $targetA[$i+3] -eq 0){continue}; for($k=0;$k -lt 4;$k++){ if($rA.Px[$i+$k] -ne $targetA[$i+$k]){$bad++;break} } }
"A verify: mismatching px = $bad ; size=$((Get-Item $tA).Length) ; bottom80 == original: " + (-not (Compare-Object ([byte[]]$rA.Px[(160*160*4)..(160*240*4-1)]) ([byte[]]$oldA.Px[(160*160*4)..(160*240*4-1)])))
$bm2=[System.Drawing.Bitmap]::new($tB); $bad=0; $badBottom=0
for($y=0;$y -lt 240;$y++){for($x=0;$x -lt 160;$x++){ $c=$bm2.GetPixel($x,$y); $o=($y*160+$x)*4; if(-not($c.A -eq 0 -and $targetB[$o+3] -eq 0) -and ($c.R -ne $targetB[$o] -or $c.G -ne $targetB[$o+1] -or $c.B -ne $targetB[$o+2] -or $c.A -ne $targetB[$o+3])){$bad++; if($y -ge 160){$badBottom++}} }}
$bm2.Dispose(); "B verify: mismatching px = $bad (bottom rows: $badBottom) ; size=$((Get-Item $tB).Length)"
