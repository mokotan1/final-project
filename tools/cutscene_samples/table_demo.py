"""Isolated teaching shots for the 20 s bartender reel. No live game state."""
from functools import lru_cache
from math import atan2, cos, degrees, pi, sin
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

RES = Path(__file__).resolve().parents[2] / "UnityPort/Assets/Resources"


def _sprite(path):
    with Image.open(RES / "GameArt" / (path + ".png")) as image:
        return image.convert("RGBA")


TABLE = _sprite("Table/spr_table")
CUE = _sprite("Table/spr_cue")
RED, YELLOW, WHITE = [_sprite("Balls/spr_ball_" + name)
                      for name in ("player", "target", "foul")]
PURPLE = Image.merge("RGBA", [channel.point(lambda p: round(p * scale))
                              for channel, scale in zip(RED.split(), (.38, .60, 1, 1))])
INK, GOLD, MINT, CORAL = "#0d2326", "#ffde75", "#83ffe2", "#ff7979"

# Table-local pixels, positive imaginary axis down. The cloth is 50..470 in Y
# and the collision radius is 16. Unfold the two reflections onto one line.
PLAYER, GOAL, FOUL = 315+192j, 727+192j, 710+362j
OTHER, HOUSE = 282+365j, 830+300j
TOP, BOTTOM = 66, 454
dy = 2 * (BOTTOM - TOP)
slope = (GOAL.real - PLAYER.real) / dy
bank1 = complex(PLAYER.real + (PLAYER.imag - TOP) * slope, TOP)
bank2 = complex(GOAL.real - (BOTTOM - GOAL.imag) * slope, BOTTOM)


def _unit(v):
    return v / abs(v)


# Each waypoint is a frame and the centre of the red ball. Slow slightly
# after each rebound. Impact happens one diameter before the other centre.
def _shot(start, end, target, *rebounds):
    points = [(start, PLAYER), *rebounds]
    return points + [(end, target - 32 * _unit(target - points[-1][1]))]


SHOTS = [
    _shot(126, 150, GOAL),
    _shot(213, 259, GOAL, (220, bank1), (243, bank2)),
    _shot(315, 339, FOUL),
]
events = [(frame / 24, "shot" if k == 0 else "cushion" if k < len(path) - 1
           else "foul" if number == 2 else "payout")
          for number, path in enumerate(SHOTS) for k, (frame, _) in enumerate(path)]


def _xy(p):
    return round(p.real), round(p.imag)


def _clamp(x):
    return max(0, min(1, x))


def _ease(x):
    x = _clamp(x)
    return x * x * (3 - 2 * x)


@lru_cache(None)
def _font(size):
    return ImageFont.truetype(str(RES / "Fonts/Galmuri11-Bold.ttf"), size)


def _label(draw, pos, text, colour, size=22):
    stroke = 2 if size <= 22 else 4
    for offset, fill in ((stroke, INK), (0, colour)):
        draw.text(_xy(pos + offset * 1j), text, anchor="mm", fill=fill,
                  stroke_width=stroke, stroke_fill=INK, font=_font(size))


def _ring(draw, pos, age, colour):
    if not 0 <= age < 11:
        return
    u = 1 - (1 - age / 11) ** 2
    r = 19 + 27 * u
    draw.ellipse([_xy(pos - r * (1+1j)), _xy(pos + r * (1+1j))],
                 outline=colour, width=max(1, round(5 * (1 - u))))
    for i in range(8):
        a = pi * i / 4
        v = complex(cos(a), sin(a))
        draw.line([_xy(pos + (r+4) * v), _xy(pos + (r+15-10*u) * v)],
                  fill=colour, width=3)


def _ball(image, pos, sprite):
    x, y = _xy(pos)
    ImageDraw.Draw(image).ellipse((x-16, y-10, x+16, y+21), fill="#0a4937")
    image.alpha_composite(sprite, (x-18, y-18))


@lru_cache(None)
def _cue(direction):
    return CUE.rotate(-degrees(atan2(-direction.imag, -direction.real)), expand=True)


def _aim(image, frame, path):
    direction = _unit(path[1][1] - PLAYER)
    wait = path[0][0] - frame
    pull = 54 * _ease((25 - wait) / 17)
    distance = 14 + (14 + pull) * _ease(wait / 3)
    cue = _cue(direction)
    centre = PLAYER - direction * (distance + CUE.width / 2)
    image.alpha_composite(cue, _xy(centre - complex(*cue.size) / 2))
    # A pointer follows the shaft during the first example.
    if path == SHOTS[0] and wait > 3:
        cursor = PLAYER - direction * (114 + pull)
        pts = [_xy(cursor + complex(x, y)) for x, y in
               ((0, 0), (0, 29), (7, 22), (13, 34), (19, 31), (13, 19), (23, 19))]
        d = ImageDraw.Draw(image)
        d.polygon(pts, fill=GOLD if pull else "white", outline=INK, width=2)
        _ring(d, cursor, 25 - wait, GOLD)


def _play(image, draw, frame, index):
    path = SHOTS[index]
    wait = path[0][0] - frame
    age = frame - path[-1][0]
    red, goal, foul = PLAYER, GOAL, FOUL
    if wait >= 0:
        _aim(image, frame, path)
    for k, ((t0, a), (t1, b)) in enumerate(zip(path, path[1:])):
        if frame >= t0:
            red = a + (b-a) * _clamp((frame-t0)/(t1-t0))
        if age < 18:
            for s in range(12, int(abs(b-a)), 15):
                p = a + _unit(b-a) * s
                past = t0 + (t1-t0) * s / abs(b-a) < frame
                colour = "#95d5b2" if past else "#fff2bd"
                draw.rectangle([_xy(p - (2+2j)), _xy(p + (2+2j))], fill=colour)
        if k < len(path)-2 and frame >= t1:
            colour = (MINT, GOLD)[k]
            _ring(draw, b, frame-t1, colour)
            if age < 10:
                _label(draw, b + (-69+41j, -71-45j)[k], ("×2", "×4")[k], colour, 33)
    if age >= 0:
        # Head-on impulse transfer. The struck ball rolls out and comes to rest.
        direction = _unit(path[-1][1] - path[-2][1])
        roll = direction * 112 * (1 - (1 - _clamp(age / 16)) ** 2)
        if index == 2:
            foul += roll
        else:
            goal += roll
        _ring(draw, red + direction * 16, age, CORAL if index == 2 else GOLD)
        pos = 480 + (154j if index == 2 else 260j) + 18j * (1 - _ease(age / 6))
        _label(draw, pos, ("100점", "400점", "파울  0점")[index],
               CORAL if index == 2 else GOLD, 55)
    return red, goal, foul


def render(t: float) -> Image.Image:
    """Render an RGBA 960×520 frame at absolute reel time t (seconds)."""
    image = TABLE.copy()
    draw = ImageDraw.Draw(image)
    frame = t * 24
    red, goal, foul = PLAYER, GOAL, FOUL
    if 4 <= t < 16:
        red, goal, foul = _play(image, draw, frame, int(t // 4) - 1)
    elif t < 4:
        for pos, name, colour, start in [(red, "내 공", CORAL, 0),
                                          (goal, "목표", GOLD, 18),
                                          (foul, "파울", "white", 36),
                                          (OTHER, "파울", "white", 36),
                                          (HOUSE, "바텐더", "#e4c3ff", 54)]:
            if frame >= start:
                _ring(draw, pos, frame - start, colour)
                _label(draw, pos - 45j, name, colour)
    for p, sprite in [(red, RED), (goal, YELLOW), (foul, WHITE),
                      (OTHER, WHITE), (HOUSE, PURPLE)]:
        _ball(image, p, sprite)
    return image
