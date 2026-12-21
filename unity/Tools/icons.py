"""Icon shapes on a 24x24 grid (y down). Each returns an SDF in grid units; scaled when drawn."""
from sdf import *


def person_shape(cx=12, top=3.0, s=1.0):
    head = circle(cx, top + 4.2 * s, 4.0 * s)
    body = inter(ellipse(cx, top + 18.5 * s, 7.8 * s, 7.6 * s), below(0) if False else above(top + 18.0 * s))
    return union(head, body)


ICONS = {}


def icon(name):
    def deco(fn):
        ICONS[name] = fn
        return fn
    return deco


@icon('home')
def _():
    house = poly([(12, 2.8), (22, 11.2), (19.5, 11.2), (19.5, 21), (4.5, 21), (4.5, 11.2), (2, 11.2)])
    return sub(grow(house, 0.6), rect(10, 14.5, 14, 22, 1.2))


@icon('play')
def _():
    return grow(poly([(8.2, 5.8), (18.6, 12), (8.2, 18.2)]), 1.4)


@icon('dice')
def _():
    b = box(12, 12, 8.6, 8.6, 2.8)
    pips = [circle(x, y, 1.6) for x, y in [(8, 8), (16, 8), (12, 12), (8, 16), (16, 16)]]
    return sub(b, *pips)


@icon('group')
def _():
    a = union(circle(9, 7.5, 3.6), inter(ellipse(9, 20.5, 7, 7.2), above(20.8)))
    b = union(circle(16.8, 8.2, 3.0), inter(ellipse(17.6, 20.2, 5.6, 6.4), above(20.8)))
    gap = union(grow(circle(9, 7.5, 3.6), 1.3), grow(inter(ellipse(9, 20.5, 7, 7.2), above(20.8)), 1.3))
    return union(a, sub(b, gap))


@icon('person')
def _():
    return union(circle(12, 7.5, 4.4), inter(ellipse(12, 21.5, 8.5, 8.2), above(21.2)))


@icon('person_add')
def _():
    p = union(circle(10, 7.5, 4.0), inter(ellipse(10, 21.5, 7.8, 7.8), above(21.2)))
    plus = union(line(19, 6, 19, 14, 2.2), line(15, 10, 23, 10, 2.2))
    return union(sub(p, grow(plus, 1.4)), plus)


@icon('leaderboard')
def _():
    return union(rect(2.5, 11, 8.5, 21, 1.3), rect(9, 4, 15, 21, 1.3), rect(15.5, 8, 21.5, 21, 1.3))


@icon('settings')
def _():
    teeth = [rotate(box(12, 3.6, 2.2, 2.4, 0.8), 12, 12, a) for a in range(0, 360, 45)]
    g = union(circle(12, 12, 7.2), *teeth)
    return sub(g, circle(12, 12, 3.0))


@icon('bell')
def _():
    body = union(inter(ellipse(12, 11.5, 6.6, 8.0), above(11.5)), rect(5.4, 11, 18.6, 17, 0))
    flare = poly([(5.4, 15), (18.6, 15), (20.5, 18.2), (3.5, 18.2)])
    return union(grow(union(body, flare), 0.3), circle(12, 20.6, 2.2), circle(12, 3.4, 1.4))


@icon('bolt')
def _():
    return grow(poly([(13.5, 2), (5, 13.6), (11, 13.6), (9.8, 22), (19, 9.8), (13, 9.8)]), 0.4)


@icon('globe')
def _():
    return union(ring(12, 12, 9, 1.9), line(3, 12, 21, 12, 1.7),
                 inter(ring(12, 12, 9, 1.9), ring(12, 12, 9, 1.9)),
                 lambda X, Y: np.abs(np.hypot((X - 12) / 4.3, (Y - 12) / 9.0) - 1) * 4.3 - 0.85)


@icon('robot')
def _():
    head = box(12, 13.5, 8.2, 6.6, 3)
    face = sub(head, circle(8.8, 12.8, 1.8), circle(15.2, 12.8, 1.8), line(9.8, 16.5, 14.2, 16.5, 1.4))
    return union(face, line(12, 3.8, 12, 7, 1.6), circle(12, 3.2, 1.8), box(2.6, 13.5, 1.2, 2.6, 1), box(21.4, 13.5, 1.2, 2.6, 1))


@icon('phone')
def _():
    b = box(12, 12, 6.6, 10.2, 2.6)
    return union(sub(b, box(12, 11.2, 4.6, 7.2, 0.8)), circle(12, 19.7, 1.1))


@icon('key')
def _():
    return union(ring(7.5, 12, 3.8, 2.6), line(11.2, 12, 21.4, 12, 2.6), line(17.6, 12, 17.6, 16.2, 2.4), line(20.8, 12, 20.8, 15, 2.4))


@icon('gift')
def _():
    boxs = union(rect(4, 11, 20, 21.2, 1.4), rect(2.8, 7.2, 21.2, 11.6, 1.2))
    boxs = sub(boxs, rect(11, 6, 13, 22, 0))
    bow = union(arc(9, 5.4, 2.6, 1.8, 0, 360), arc(15, 5.4, 2.6, 1.8, 0, 360))
    bow = sub(bow, rect(0, 7.2, 24, 12, 0))
    return union(boxs, bow, rect(11, 4, 13, 7.2, 0))


@icon('task')
def _():
    return union(ring(12, 12, 9, 2), polyline([(7.6, 12.4), (10.6, 15.4), (16.6, 9)], 2.2))


@icon('check')
def _():
    return polyline([(4.5, 12.8), (9.5, 17.8), (19.8, 6.8)], 3.2)


@icon('check_circle')
def _():
    return sub(circle(12, 12, 10), polyline([(7.2, 12.4), (10.6, 15.6), (16.8, 9)], 2.4))


@icon('circle_empty')
def _():
    return ring(12, 12, 9, 2.2)


@icon('trophy')
def _():
    cup = inter(circle(12, 4.5, 8.2), above(4.5 + 0.01) if False else below(3.5))
    cup = union(inter(ellipse(12, 4, 7.2, 9.4), below(3.6)), rect(4.8, 3, 19.2, 5, 0.6))
    handles = union(arc(4.8, 7.4, 2.6, 1.8, 90, 270), arc(19.2, 7.4, 2.6, 1.8, 270, 90))
    stem = rect(10.6, 12.5, 13.4, 17.5)
    base = rect(6.8, 17.6, 17.2, 21, 1.2)
    return union(cup, handles, stem, base)


@icon('chevron_right')
def _():
    return polyline([(9, 5.5), (15.5, 12), (9, 18.5)], 2.6)


@icon('chevron_left')
def _():
    return polyline([(15, 5.5), (8.5, 12), (15, 18.5)], 2.6)


@icon('arrow_back')
def _():
    return union(line(5, 12, 20, 12, 2.4), polyline([(11.5, 5.5), (5, 12), (11.5, 18.5)], 2.4))


@icon('arrow_forward')
def _():
    return union(line(4, 12, 19, 12, 2.4), polyline([(12.5, 5.5), (19, 12), (12.5, 18.5)], 2.4))


@icon('close')
def _():
    return union(line(6, 6, 18, 18, 2.6), line(18, 6, 6, 18, 2.6))


@icon('menu')
def _():
    return union(line(4, 6.5, 20, 6.5, 2.4), line(4, 12, 20, 12, 2.4), line(4, 17.5, 20, 17.5, 2.4))


def speaker():
    return grow(poly([(3.5, 9), (7.5, 9), (12.5, 4.5), (12.5, 19.5), (7.5, 15), (3.5, 15)]), 0.5)


@icon('volume_on')
def _():
    return union(speaker(), arc(12.5, 12, 4.4, 2, -55, 55), arc(12.5, 12, 8.2, 2, -55, 55))


@icon('volume_off')
def _():
    return union(speaker(), line(15.5, 9, 21, 14.5, 2.2), line(21, 9, 15.5, 14.5, 2.2))


@icon('music')
def _():
    return union(ellipse(8, 18, 3.8, 3.2), line(11.2, 18, 11.2, 4, 2.2), poly([(10.2, 3), (19, 5.6), (19, 10), (10.2, 7.6)]))


@icon('refresh')
def _():
    return union(arc(12, 12.5, 7.5, 2.4, -30, 270), poly([(19.8, 3.5), (20.6, 11.2), (13.4, 8.2)]))


@icon('help')
def _():
    q = union(arc(12, 9.4, 3.4, 2.2, 180, 60), line(13.7, 12.3, 12, 14, 2.2), line(12, 14, 12, 15, 2.2))
    return union(ring(12, 12, 9.4, 2), q, circle(12, 18, 1.4))


@icon('logout')
def _():
    door = sub(rect(3, 3, 13, 21, 2), rect(5.2, 5.2, 13.5, 18.8, 0.6))
    arrow = union(line(9.5, 12, 20, 12, 2.4), polyline([(16, 7.8), (20.4, 12), (16, 16.2)], 2.4))
    return union(sub(door, grow(arrow, 1.2)), arrow)


@icon('crown')
def _():
    c = poly([(2.6, 7.8), (7.6, 12.4), (12, 4.6), (16.4, 12.4), (21.4, 7.8), (19.2, 17.6), (4.8, 17.6)])
    return union(grow(c, 0.5), rect(4.8, 18.8, 19.2, 21, 1), circle(2.6, 7, 1.7), circle(12, 3.8, 1.7), circle(21.4, 7, 1.7))


@icon('star')
def _():
    return grow(star(12, 12.6, 10, 4.3), 0.6)


@icon('sparkle')
def _():
    return union(grow(star(10, 12.5, 8.5, 2.2, 4, -90), 0.4), grow(star(18.5, 5.5, 4, 1.1, 4, -90), 0.3))


@icon('copy')
def _():
    back = sub(rect(3, 3, 15, 17, 2.2), rect(5.2, 5.2, 12.8, 14.8, 0.8))
    front = rect(8.5, 8, 21, 21.5, 2.2)
    return union(sub(back, grow(front, 1.6)), sub(front, rect(10.7, 10.2, 18.8, 19.3, 0.8)))


@icon('share')
def _():
    return union(circle(18, 5.2, 3), circle(6, 12, 3), circle(18, 18.8, 3), line(6, 12, 18, 5.2, 1.9), line(6, 12, 18, 18.8, 1.9))


@icon('add')
def _():
    return union(line(12, 4.5, 12, 19.5, 3), line(4.5, 12, 19.5, 12, 3))


@icon('fire')
def _():
    outer = union(circle(12, 15, 6.8), poly([(12, 1.8), (17.6, 9.5), (18.8, 15), (5.2, 15), (6.6, 9.8), (9, 11.8)]))
    inner = union(circle(12, 17, 3), poly([(12, 10.4), (14.8, 15), (9.2, 15)]))
    return sub(grow(outer, 0.3), inner)


@icon('swords')
def _():
    a = union(line(4, 4, 15, 15, 2.4), line(13, 18.5, 18.5, 13, 2.4), line(17, 17, 20.5, 20.5, 2.6))
    b = union(line(20, 4, 9, 15, 2.4), line(11, 18.5, 5.5, 13, 2.4), line(7, 17, 3.5, 20.5, 2.6))
    return union(a, b)


@icon('edit')
def _():
    body = rotate(box(12, 12, 2.8, 8.6, 0.6), 12, 12, 45)
    tip = poly([(3.2, 20.8), (4.4, 15.6), (8.4, 19.6)])
    return union(sub(body, rotate(rect(9.2, 2, 14.8, 5.2), 12, 12, 45)), tip, rotate(box(12, 4.8, 2.8, 1.6, 0.8), 12, 12, 45))


@icon('grid')
def _():
    return union(rect(3, 3, 11, 11, 1.8), rect(13, 3, 21, 11, 1.8), rect(3, 13, 11, 21, 1.8), rect(13, 13, 21, 21, 1.8))


@icon('pawn')
def _():
    return union(circle(12, 6.6, 3.8), poly([(9.4, 9.5), (14.6, 9.5), (17, 18), (7, 18)]), rect(5, 17.6, 19, 21.4, 1.4), rect(8.6, 9.6, 15.4, 11.4, 0.8))


@icon('medal')
def _():
    ribbon = union(poly([(5.5, 2), (10, 2), (13, 9), (9, 10.5)]), poly([(18.5, 2), (14, 2), (11, 9), (15, 10.5)]))
    return union(sub(ribbon, grow(circle(12, 15, 6.6), 1.3)), sub(circle(12, 15, 6.6), grow(star(12, 15.3, 3.8, 1.7), 0.2)))


@icon('spin')
def _():
    a = union(arc(12, 12, 7.6, 2.4, 200, 330), poly([(20.8, 5.4), (20.6, 12.2), (14.6, 8.6)]))
    b = union(arc(12, 12, 7.6, 2.4, 20, 150), poly([(3.2, 18.6), (3.4, 11.8), (9.4, 15.4)]))
    return union(a, b)


@icon('lock')
def _():
    shackle = union(arc(12, 8.6, 4.4, 2.4, 180, 360), line(7.6, 8.6, 7.6, 11, 2.4), line(16.4, 8.6, 16.4, 11, 2.4))
    return union(sub(rect(4.5, 11, 19.5, 21.5, 2.2), circle(12, 15.6, 1.6), line(12, 15.6, 12, 18.4, 1.4)), shackle)


@icon('mood')
def _():
    return union(ring(12, 12, 9.2, 2), circle(8.6, 9.6, 1.5), circle(15.4, 9.6, 1.5), arc(12, 12.2, 4.8, 2, 25, 155))


@icon('list')
def _():
    return union(circle(4.5, 6.5, 1.6), circle(4.5, 12, 1.6), circle(4.5, 17.5, 1.6),
                 line(8.5, 6.5, 20.5, 6.5, 2.2), line(8.5, 12, 20.5, 12, 2.2), line(8.5, 17.5, 20.5, 17.5, 2.2))


@icon('pause')
def _():
    return union(rect(6, 4.5, 10, 19.5, 1.4), rect(14, 4.5, 18, 19.5, 1.4))


@icon('cloud_off')
def _():
    cloud = union(circle(9, 13, 4.6), circle(14.5, 10.6, 5.6), rect(5, 13, 20, 18.4, 3.4), circle(18.2, 14.2, 3.8))
    slash = line(4, 3.5, 20.5, 21, 2.2)
    return union(sub(cloud, grow(slash, 1.6)), slash)


@icon('timer')
def _():
    return union(ring(12, 13.5, 8, 2.1), line(12, 13.5, 12, 9, 2.2), line(12, 13.5, 15, 15.5, 2.2), line(9.5, 2.8, 14.5, 2.8, 2.2), line(18.6, 5.8, 20, 4.4, 2))


@icon('info')
def _():
    return union(ring(12, 12, 9.4, 2), line(12, 11, 12, 17, 2.4), circle(12, 7.4, 1.5))


@icon('trash')
def _():
    can = sub(poly([(5.5, 7.5), (18.5, 7.5), (17.2, 21), (6.8, 21)]), line(10, 10.5, 10, 18, 1.6), line(14, 10.5, 14, 18, 1.6))
    return union(grow(can, 0.3), line(3.5, 5.5, 20.5, 5.5, 2.2), rect(9, 2.4, 15, 5, 1))


@icon('login')
def _():
    door = sub(rect(11, 3, 21, 21, 2), rect(11, 5.2, 18.8, 18.8, 0.6))
    arrow = union(line(3, 12, 13.5, 12, 2.4), polyline([(9.5, 7.8), (13.9, 12), (9.5, 16.2)], 2.4))
    return union(door, arrow)


@icon('link')
def _():
    a = rotate(sub(box(8.4, 12, 6, 3.6, 3.6), box(8.4, 12, 3.8, 1.4, 1.4)), 12, 12, -45)
    b = rotate(sub(box(15.6, 12, 6, 3.6, 3.6), box(15.6, 12, 3.8, 1.4, 1.4)), 12, 12, -45)
    return union(a, b, rotate(line(9.4, 12, 14.6, 12, 2), 12, 12, -45))


@icon('emoji')
def _():
    return union(sub(circle(12, 12, 10), circle(8.6, 9.6, 1.5), circle(15.4, 9.6, 1.5), arc(12, 12.2, 4.8, 2, 25, 155)))


@icon('send')
def _():
    return grow(poly([(3, 3.5), (21.5, 12), (3, 20.5), (5.5, 12)]), 0.4)


@icon('vibration')
def _():
    ph = sub(box(12, 12, 4.6, 8.8, 1.8), box(12, 12, 2.6, 6.6, 0.4))
    return union(ph, line(3.4, 8, 3.4, 16, 2), line(20.6, 8, 20.6, 16, 2))


@icon('wallet')
def _():
    w = sub(rect(3, 6, 21, 20, 2.4), rect(14, 10.6, 22, 15.4, 2))
    return union(w, circle(16.6, 13, 1.3), rect(5, 3.5, 17, 6.5, 1.2))
