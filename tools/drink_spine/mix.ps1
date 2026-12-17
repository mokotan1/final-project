# Run from the repository root after preview.py.
$ErrorActionPreference = 'Stop'
$base = 'output/drink-preview'
$audio = 'UnityPort/Assets/Resources/Audio'
$names = 'Cocktail','Beer','Whisky','Vodka','Gin'
$names | ForEach-Object { "file '$_.mp4'" } | Set-Content -Encoding ascii "$base/order.txt"
$mix = @'
[1:a]atempo=1.36,afade=t=out:st=1.08:d=0.1,adelay=50:all=1[shake];
[2:a]asplit=4[a][b][c][d];
[a]adelay=1480:all=1[cocktail];
[3:a]adelay=3700:all=1[beer];
[4:a]asplit=2[e][f];
[e]volume=0.68,adelay=6430:all=1[ice];
[b]atempo=0.67,adelay=6900:all=1[whisky];
[c]atempo=0.65,adelay=10100:all=1[vodka];
[d]atempo=1.07,adelay=13120:all=1[gin];
[f]volume=0.36,adelay=14770:all=1[stir];
[shake][cocktail][beer][ice][whisky][vodka][gin][stir]amix=inputs=8:normalize=0,alimiter=limit=0.80:level=false:latency=1,apad=whole_dur=16[out]
'@
ffmpeg -v error -y -f concat -safe 1 -i "$base/order.txt" -i "$audio/snd_shaker.wav" -i "$audio/snd_spirit_pour.wav" -i "$audio/snd_beer_pour.wav" -i "$audio/snd_ice.wav" -filter_complex $mix -map 0:v -map '[out]' -c:v copy -c:a aac -ar 48000 -b:a 192k -t 16 -movflags +faststart "$base/Bartender.mp4"
if ($LASTEXITCODE) { throw 'FFmpeg export failed' }
