param([string]$Path)
$b=[IO.File]::ReadAllBytes($Path)
"file=$($b.Length) hdrSize=$([BitConverter]::ToUInt32($b,0)) frames=$([BitConverter]::ToUInt16($b,6)) $([BitConverter]::ToUInt16($b,8))x$([BitConverter]::ToUInt16($b,10)) depth=$([BitConverter]::ToUInt16($b,12))"
$pos=128
for($f=0;$f -lt [BitConverter]::ToUInt16($b,6);$f++){
 $fs=[BitConverter]::ToUInt32($b,$pos); $old=[BitConverter]::ToUInt16($b,$pos+6); $new=[BitConverter]::ToUInt32($b,$pos+12)
 "frame $f bytes=$fs oldChunks=$old newChunks=$new"
 $cp=$pos+16; $n= if($new -ne 0){$new}else{$old}
 for($i=0;$i -lt $n;$i++){ $sz=[BitConverter]::ToUInt32($b,$cp); $t=[BitConverter]::ToUInt16($b,$cp+4)
  $extra=""; if($t -eq 0x2005){ $extra=" CEL layer=$([BitConverter]::ToUInt16($b,$cp+6)) x=$([BitConverter]::ToInt16($b,$cp+8)) y=$([BitConverter]::ToInt16($b,$cp+10)) op=$($b[$cp+12]) type=$([BitConverter]::ToUInt16($b,$cp+13)) w=$([BitConverter]::ToUInt16($b,$cp+22)) h=$([BitConverter]::ToUInt16($b,$cp+24))" }
  if($t -eq 0x2004){ $extra=" LAYER flags=$([BitConverter]::ToUInt16($b,$cp+6)) type=$([BitConverter]::ToUInt16($b,$cp+8))" }
  "  chunk$i type=0x{0:X4} size=$sz$extra" -f $t; $cp+=$sz }
 $pos+=$fs }
