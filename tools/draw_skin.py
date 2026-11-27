"""Draw original, layered whale-girl skin and export lossless transparent PNGs.
Run: python3 tools/draw_skin.py (requires cairosvg only when rebuilding art).
The shipped desktop EXE needs no Python or SVG runtime.
"""
from pathlib import Path
import json
import cairosvg

ROOT = Path(__file__).resolve().parents[1]
SKIN = ROOT / 'skins' / 'whale-girl'
SKIN.mkdir(parents=True, exist_ok=True)
DEFS = '''<defs>
<linearGradient id="hood" x1=".2" y1="0" x2=".85" y2="1" gradientUnits="objectBoundingBox"><stop stop-color="#8ac5ff"/><stop offset=".5" stop-color="#4e8ff4"/><stop offset="1" stop-color="#3469cf"/></linearGradient>
<linearGradient id="hair" x1="0" y1="0" x2=".8" y2="1"><stop stop-color="#ffffff"/><stop offset=".62" stop-color="#eef5ff"/><stop offset="1" stop-color="#b9ccef"/></linearGradient>
<linearGradient id="skin" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff6f0"/><stop offset="1" stop-color="#ffe4dd"/></linearGradient>
<linearGradient id="eye" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#244596"/><stop offset=".5" stop-color="#4c95e6"/><stop offset="1" stop-color="#8ae4fa"/></linearGradient>
<linearGradient id="keybase" x1="0" y1="0" x2=".2" y2="1"><stop stop-color="#f8fbff"/><stop offset="1" stop-color="#b2c5ed"/></linearGradient>
<radialGradient id="cheek"><stop stop-color="#f7a4b3" stop-opacity=".67"/><stop offset="1" stop-color="#f7a4b3" stop-opacity="0"/></radialGradient>
</defs>'''

layers = {}
layers['tail'] = '''
<g stroke="#315ca6" stroke-width="4.5" stroke-linejoin="round">
 <path d="M408 484C476 511 534 500 531 446C529 424 517 411 516 390C531 397 539 412 539 425C552 409 575 409 589 416C572 428 555 435 552 457C551 524 465 558 407 527Z" fill="url(#hood)"/>
 <path d="M432 515C476 532 529 504 537 464" stroke="#a6d8ff" stroke-width="7" fill="none" stroke-linecap="round"/>
 <path d="M546 431Q565 416 582 418M533 432Q523 411 521 399" fill="none" stroke="#a6d8ff" stroke-width="4" stroke-linecap="round"/>
</g>'''

layers['body'] = '''
<g stroke="#345992" stroke-width="4" stroke-linejoin="round" stroke-linecap="round">
 <!-- little feet and scalloped hem -->
 <path d="M248 505L246 545Q246 560 271 557L292 553L291 515M350 515L350 551Q372 565 394 554L389 506" fill="#eaf4ff"/>
 <path d="M244 545Q267 549 292 544L292 557Q264 571 244 559ZM350 546Q375 554 395 545L398 558Q373 571 350 558Z" fill="#4c80d6"/>
 <!-- hair behind the shoulders -->
 <path d="M191 277Q164 357 193 428Q174 453 205 475Q225 485 238 472Q221 448 239 421L246 299ZM439 272Q474 355 446 422Q466 452 440 476Q414 487 406 468Q425 448 406 417L400 293Z" fill="url(#hair)"/>
 <path d="M204 400Q194 435 210 454M433 399Q446 428 433 451" fill="none" stroke="#acc2e8" stroke-width="3"/>
 <!-- sleeves -->
 <path d="M241 379Q203 377 186 425L180 464Q192 480 226 475L247 439ZM396 378Q437 381 454 422L461 464Q448 480 414 474L393 436Z" fill="url(#hood)"/>
 <path d="M184 453Q204 461 229 453L228 475Q204 486 178 471Z M413 454Q436 461 457 453L464 471Q440 486 416 475Z" fill="#e9f4ff"/>
 <!-- hooded dress -->
 <path d="M249 371Q319 349 391 372L411 469Q412 487 431 512Q411 531 388 525Q369 543 345 529Q322 545 300 530Q271 544 251 527Q227 533 211 513Q235 481 235 461Z" fill="url(#hood)"/>
 <path d="M283 392Q321 382 357 393L375 471Q364 495 320 499Q277 497 267 473Z" fill="#f5fbff" stroke="#7aabdf" stroke-width="3"/>
 <path d="M288 477Q319 490 354 478" fill="none" stroke="#cce8f5" stroke-width="3"/>
 <!-- small whale logo on belly, original silhouette -->
 <path d="M296 446Q305 432 326 440Q339 446 346 438Q346 449 337 453Q323 469 307 458Q296 457 296 446ZM340 440Q340 428 351 431Q348 440 340 440Z" fill="#77b7ec" stroke="none"/>
 <circle cx="305" cy="448" r="2" fill="#416aab" stroke="none"/>
 <path d="M306 434Q300 428 303 425M309 433Q313 427 311 424" fill="none" stroke="#8bcbef" stroke-width="3"/>
 <!-- sailor collar and scarf -->
 <path d="M251 368L281 384L321 410L360 385L390 369L395 398L349 423L321 411L292 423L245 398Z" fill="#edf7ff"/>
 <path d="M254 383L292 408M386 383L349 408" stroke="#9ac8ed" stroke-width="3"/>
 <path d="M319 406Q292 389 286 407Q282 424 314 419L306 442L320 433L334 441L328 418Q359 426 355 407Q349 390 323 406" fill="#83c5ed" stroke-width="3"/>
 <circle cx="321" cy="411" r="9" fill="#dff8ff" stroke-width="3"/>
 <!-- round whale hood -->
 <path d="M162 275Q141 204 188 159Q231 112 299 119Q322 101 340 114Q354 82 387 85Q377 113 356 125Q424 121 468 169Q510 216 477 296L454 349Q436 373 409 369L226 371Q190 373 177 345Z" fill="url(#hood)"/>
 <path d="M179 241Q169 205 202 175Q239 144 292 142" fill="none" stroke="#c1e4ff" stroke-width="10" opacity=".7"/>
 <path d="M357 125Q370 104 381 96" fill="none" stroke="#a8d8ff" stroke-width="4"/>
 <!-- hood side fins -->
 <path d="M170 258Q139 234 121 253Q135 283 167 289M478 254Q503 232 520 248Q511 279 478 290" fill="#6ca9f4"/>
 <path d="M142 257L161 273M500 254L485 271" fill="none" stroke="#bbdeff" stroke-width="4"/>
 <!-- light inner hood rim -->
 <path d="M202 237Q218 192 318 193Q414 192 440 239L439 320Q426 369 321 382Q221 380 200 328Z" fill="#e8f4ff" stroke="#a3c9f1" stroke-width="5"/>
 <!-- face base -->
 <path d="M221 241Q254 203 320 209Q394 204 420 245L416 305Q408 354 321 368Q239 355 226 311Z" fill="url(#skin)" stroke="#b38586" stroke-width="3"/>
 <!-- silver white bangs -->
 <path d="M211 262Q205 205 254 196Q294 180 329 198Q386 182 424 230L429 273Q408 260 396 235L380 269Q357 254 348 227Q338 256 317 267Q300 258 293 238Q278 264 255 268L248 248Q231 270 218 280Z" fill="url(#hair)" stroke="#9bb4da" stroke-width="3.5"/>
 <path d="M270 207Q286 211 292 225M334 207L343 218M379 210L391 224" fill="none" stroke="#ffffff" stroke-width="7"/>
 <!-- long face-framing locks -->
 <path d="M216 237Q199 271 205 309Q202 344 189 361Q203 373 225 355Q218 379 232 390Q251 367 241 335Q235 303 241 270Z M420 237Q441 272 435 311Q435 341 450 361Q433 376 414 355Q420 381 407 389Q388 365 398 334Q404 302 398 269Z" fill="url(#hair)" stroke="#9bb4da" stroke-width="3.5"/>
 <path d="M218 277Q216 315 211 334M419 277Q425 310 429 333" stroke="#ffffff" stroke-width="6" fill="none"/>
 <!-- whale's sleepy eyes, atop hood -->
 <path d="M278 172q6 -6 12 0M350 172q6 -6 12 0" stroke="#31569a" stroke-width="4" fill="none"/>
 <path d="M309 179q10 10 20 0" stroke="#31569a" stroke-width="3" fill="none"/>
 <ellipse cx="263" cy="181" rx="10" ry="4" fill="#b2dcff" stroke="none"/><ellipse cx="374" cy="181" rx="10" ry="4" fill="#b2dcff" stroke="none"/>
 <!-- little star hair clip -->
 <path d="M419 267L423 277L434 278L426 285L428 296L419 290L410 295L412 284L405 277L415 276Z" fill="#ffe6a2" stroke="#d2a867" stroke-width="2.5"/>
</g>'''

COMMON_FACE = '''<ellipse cx="260" cy="326" rx="27" ry="14" fill="url(#cheek)"/><ellipse cx="380" cy="326" rx="27" ry="14" fill="url(#cheek)"/>
<path d="M254 327l3 -5M263 329l3 -5M375 329l3 -5M384 327l3 -5" fill="none" stroke="#efadb8" stroke-width="2" stroke-linecap="round"/>
<path d="M314 339q7 7 14 0" fill="none" stroke="#ac697a" stroke-width="3" stroke-linecap="round"/>'''

def eye(x):
    return f'''<g transform="translate({x} 0)">
<path d="M-19 285Q-1 274 17 285L16 307Q14 325 0 326Q-17 323 -18 307Z" fill="#fff" stroke="#3a4d78" stroke-width="3"/>
<ellipse cx="0" cy="302" rx="13" ry="21" fill="url(#eye)"/>
<ellipse cx="0" cy="300" rx="6.5" ry="12" fill="#244881"/>
<path d="M-8 313Q0 321 8 313" fill="none" stroke="#b0f5ff" stroke-width="3" stroke-linecap="round"/>
<ellipse cx="-5" cy="288" rx="6" ry="7" fill="#fff"/><circle cx="7" cy="304" r="3" fill="#fff"/>
<path d="M-22 286Q-3 275 17 284M-19 284L-23 279" fill="none" stroke="#3b496f" stroke-width="4" stroke-linecap="round"/>
<path d="M-16 269Q-3 265 10 269" fill="none" stroke="#9d91a3" stroke-width="3" stroke-linecap="round"/>
</g>'''

layers['face'] = COMMON_FACE + eye(276) + eye(364)
layers['blink'] = COMMON_FACE + '''<g fill="none" stroke="#4a547c" stroke-width="4.5" stroke-linecap="round"><path d="M256 303Q275 315 294 303M345 303Q364 315 382 303"/><path d="M259 307l-4 4M379 307l4 4" stroke-width="3"/></g>'''
layers['happy'] = COMMON_FACE.replace('<path d="M314 339q7 7 14 0" fill="none" stroke="#ac697a" stroke-width="3" stroke-linecap="round"/>', '<path d="M307 336Q320 343 333 336Q331 356 320 356Q310 354 307 336" fill="#cd7c8e" stroke="#ac697a" stroke-width="2.5"/><path d="M313 351Q320 345 328 351" fill="#ffb6bd"/>') + '''<g fill="none" stroke="#425582" stroke-width="5" stroke-linecap="round"><path d="M255 305Q274 282 294 305M345 305Q364 282 383 305"/></g><path d="M243 288L238 278M396 288L401 278" stroke="#8dc5f0" stroke-width="3" stroke-linecap="round"/>'''

# Mechanical keyboard, softly isometric. Individual keytops are deliberately
# real SVG geometry; the same layer works in browser and the native pet.
keyboard = '''<g stroke="#6e91c3" stroke-width="3" stroke-linejoin="round">
<path d="M156 497Q155 486 170 486L470 486Q483 486 486 498L501 550Q505 562 490 568L155 568Q137 564 142 551Z" fill="#87a9dc"/>
<path d="M156 492Q158 483 169 483L471 483Q483 483 485 493L497 542Q501 552 489 555L154 555Q141 552 145 542Z" fill="url(#keybase)"/>
<path d="M155 559L489 559" stroke="#b9d4fa" stroke-width="3"/>
</g>'''
for row in range(3):
    for col in range(12):
        x = 165 + col*25 - row*3
        y = 494 + row*16
        color = '#91b9f3' if (row, col) in ((0,0),(1,11),(2,11)) else '#f7fbff'
        keyboard += f'<rect x="{x}" y="{y}" width="21" height="11" rx="3" fill="{color}" stroke="#a3b9dc" stroke-width="1.4"/>'
for x,w,c in ((160,35,'#d1e3fb'),(200,35,'#eaf4ff'),(240,150,'#a7d3f4'),(395,33,'#edf5ff'),(433,44,'#d1e3fb')):
    keyboard += f'<rect x="{x}" y="542" width="{w}" height="8" rx="3" fill="{c}" stroke="#9db6db" stroke-width="1.4"/>'
layers['keyboard'] = keyboard

# Hands share exact shoulder anchors, while sleeves flex and palms land on keys.
def hand(right=False, down=False):
    transform = 'translate(640 0) scale(-1 1)' if right else ''
    if down:
        content = '''<path d="M202 441Q222 433 243 451L269 492Q264 508 240 509L209 478Q196 466 202 441Z" fill="url(#hood)"/>
<path d="M237 482L251 475L266 493L253 510L240 510L229 494Z" fill="#edf7ff" stroke="#8db7e6" stroke-width="3"/>
<path d="M252 494Q269 486 281 493L294 503Q300 513 291 520Q288 524 281 521Q274 526 269 523Q259 527 253 522L244 511Q242 501 252 494Z" fill="url(#skin)" stroke="#b88991" stroke-width="3"/>
<path d="M273 508l8 9M263 513l6 8M285 505l7 6" stroke="#dbadb0" stroke-width="2" fill="none"/>
<path d="M260 532L285 532" stroke="#85c8ff" stroke-width="4" opacity=".8"/>'''
    else:
        content = '''<path d="M201 442Q218 432 239 446L262 467Q264 478 247 489Q225 495 215 480L202 469Q197 454 201 442Z" fill="url(#hood)"/>
<path d="M239 460Q250 458 262 470L264 481Q257 491 244 492L232 481Z" fill="#f2f9ff" stroke="#8db7e6" stroke-width="3"/>
<path d="M256 468Q267 457 278 465L291 477Q298 486 288 493Q284 495 279 492Q273 498 267 493Q259 497 253 492L246 482Q245 475 256 468Z" fill="url(#skin)" stroke="#b88991" stroke-width="3"/>
<path d="M269 477l10 13M279 474l10 11" stroke="#dbadb0" stroke-width="2" fill="none"/>'''
    return f'<g transform="{transform}" stroke="#345992" stroke-width="4" stroke-linejoin="round" stroke-linecap="round">{content}</g>'

layers['left-up'] = hand()
layers['left-down'] = hand(down=True)
layers['right-up'] = hand(right=True)
layers['right-down'] = hand(right=True, down=True)

for name, artwork in layers.items():
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="640" height="640" viewBox="0 0 640 640">{DEFS}{artwork}</svg>'
    (SKIN / f'{name}.svg').write_text(svg, encoding='utf-8')
    cairosvg.svg2png(bytestring=svg.encode(), write_to=str(SKIN / f'{name}.png'), output_width=640, output_height=640)

mapping = {'body':'body.png','face':'face.png','blink':'blink.png','happy':'happy.png','keyboard':'keyboard.png','leftUp':'left-up.png','leftDown':'left-down.png','rightUp':'right-up.png','rightDown':'right-down.png','tail':'tail.png'}
manifest = {'id':'deepseek-whale-girl','name':'小鲸 · 鲸鱼娘','version':'1.0.0','width':640,'height':640,'author':'WhaleGirl project','description':'DeepSeek 蓝白鲸鱼主题的原创同人桌宠。非官方产品。','layers':mapping}
(SKIN/'skin.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
composition = ['tail','body','face','keyboard','left-up','right-up']
svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="640" height="640" viewBox="0 0 640 640">{DEFS}'+''.join(layers[name] for name in composition)+'</svg>'
(SKIN/'preview.svg').write_text(svg, encoding='utf-8')
cairosvg.svg2png(bytestring=svg.encode(), write_to=str(SKIN/'preview.png'))
# A dedicated small icon (no external icon conversion dependency at runtime).
from PIL import Image
icon = Image.open(SKIN/'preview.png').convert('RGBA')
(ROOT/'desktop').mkdir(exist_ok=True)
icon.save(ROOT/'desktop'/'whale.ico', sizes=[(16,16),(32,32),(48,48),(64,64),(128,128),(256,256)])
print(f'Created {len(layers)} transparent layers, manifest, preview and Windows icon.')
