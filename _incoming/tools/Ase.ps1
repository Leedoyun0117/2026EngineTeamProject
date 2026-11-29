Add-Type -AssemblyName System.Drawing
function Read-Ase([string]$path) {
  $b = [IO.File]::ReadAllBytes($path)
  $W = [BitConverter]::ToUInt16($b,8); $H = [BitConverter]::ToUInt16($b,10)
  $frames = [BitConverter]::ToUInt16($b,6)
  $buf = New-Object 'byte[]' ($W*$H*4)   # RGBA
  $layers = New-Object System.Collections.ArrayList
  $pos = 128
  # only frame 0
  $fsize = [BitConverter]::ToUInt32($b,$pos)
  $nch = [BitConverter]::ToUInt32($b,$pos+12); if ($nch -eq 0) { $nch = [BitConverter]::ToUInt16($b,$pos+6) }
  $cp = $pos + 16
  for ($i=0; $i -lt $nch; $i++) {
    $csz = [BitConverter]::ToUInt32($b,$cp); $ct = [BitConverter]::ToUInt16($b,$cp+4)
    if ($ct -eq 0x2004) {
      $flags = [BitConverter]::ToUInt16($b,$cp+6)
      $blend = [BitConverter]::ToUInt16($b,$cp+6+2+2+2+2+2+2)
      [void]$layers.Add(@{vis=(($flags -band 1) -eq 1); blend=$blend})
    } elseif ($ct -eq 0x2005) {
      $li = [BitConverter]::ToUInt16($b,$cp+6)
      $cx = [BitConverter]::ToInt16($b,$cp+8); $cy = [BitConverter]::ToInt16($b,$cp+10)
      $op = $b[$cp+12]; $ctype = [BitConverter]::ToUInt16($b,$cp+13)
      if ($ctype -eq 2 -and $layers[$li].vis) {
        $cw = [BitConverter]::ToUInt16($b,$cp+22); $ch = [BitConverter]::ToUInt16($b,$cp+24)
        $ms = New-Object IO.MemoryStream($b, ($cp+26+2), ($csz-26-2))
        $ds = New-Object IO.Compression.DeflateStream($ms,[IO.Compression.CompressionMode]::Decompress)
        $raw = New-Object 'byte[]' ($cw*$ch*4); $off=0
        while ($off -lt $raw.Length) { $n=$ds.Read($raw,$off,$raw.Length-$off); if ($n -le 0) {break}; $off+=$n }
        for ($y=0;$y -lt $ch;$y++){ for($x=0;$x -lt $cw;$x++){
          $dx=$cx+$x; $dy=$cy+$y; if($dx -lt 0 -or $dy -lt 0 -or $dx -ge $W -or $dy -ge $H){continue}
          $s=($y*$cw+$x)*4; $d=($dy*$W+$dx)*4
          $sa=[int]$raw[$s+3]*$op/255.0/255.0; $da=$buf[$d+3]/255.0
          $oa=$sa+$da*(1-$sa)
          if($oa -gt 0){ for($k=0;$k -lt 3;$k++){ $buf[$d+$k]=[byte][math]::Round(($raw[$s+$k]*$sa+$buf[$d+$k]*$da*(1-$sa))/$oa) }; $buf[$d+3]=[byte][math]::Round($oa*255) }
        }}
      }
    }
    $cp += $csz
  }
  return @{W=$W;H=$H;Px=$buf;Frames=$frames;Layers=$layers.Count}
}
function Get-Px($img,$x,$y){ $o=($y*$img.W+$x)*4; return ,@($img.Px[$o],$img.Px[$o+1],$img.Px[$o+2],$img.Px[$o+3]) }
function Save-Png($img,[string]$path){
  $bm=New-Object System.Drawing.Bitmap($img.W,$img.H,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  for($y=0;$y -lt $img.H;$y++){for($x=0;$x -lt $img.W;$x++){$p=Get-Px $img $x $y; $bm.SetPixel($x,$y,[System.Drawing.Color]::FromArgb($p[3],$p[0],$p[1],$p[2]))}}
  $bm.Save($path,[System.Drawing.Imaging.ImageFormat]::Png); $bm.Dispose()
}
