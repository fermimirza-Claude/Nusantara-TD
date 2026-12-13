from dataclasses import dataclass
from itertools import combinations

# Parity with Data/ElementCatalog.cs: ElementProfile. IDs must remain stable.
@dataclass(frozen=True)
class Profile:
    damage: float = 1.0
    speed: float = 1.0
    range: float = 1.0
    armor: float = 0.0
    slow: float = 0.0
    burn: float = 0.0
    stun: float = 0.0
    aura_damage: float = 0.0
    aura_speed: float = 0.0
    shock: float = 0.0
    purify: float = 0.0
    curse: float = 0.0

def profile(elements):
    f,w,e,g,t,i,l,d = (x in elements for x in range(1,9))
    return Profile(min(1.18,(1.12 if f else 1)*(1.03 if f and w else 1)*(1.06 if d else 1)*(1.04 if t else 1)),
        (1.10 if g else 1)*(1.03 if f and g else 1)*(1.02 if t and g else 1),
        min(1.13,(1.08 if w else 1)*(1.03 if w and g else 1)*(1.03 if i else 1)),
        min(.12,((.10 if g else .06) if e else 0)+(.04 if l and e else 0)),
        (.22 if w else .20 if e else .18 if g else .16) if i else (.18 if e else .12) if w else 0,
        (.12 if e else .11 if d else .10 if l else .08) if f else 0,
        (.12 if g else .11 if t else .08) if e else .08 if t and i else 0,
        (.02 if e else 0)+(.03 if l else 0), (.04 if g else 0)+(.02 if t and l else 0),
        (.10 if f else .09 if w else .08 if g else .07 if d else .06) if t else 0,
        (.16 if d else .15 if f else .14 if i else .12) if l else 0,
        (.10 if w else .09 if e or i else .08 if g else .07) if d else 0)

def cost(base, fusion):
    return round(base*(1.25 if fusion else .75))

RECIPES=[(x,) for x in range(1,9)]+list(combinations(range(1,9),2))
BURN_DURATION=1.2
SLOW_DURATION=.65
STUN_COOLDOWN=1.0
