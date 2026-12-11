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

def profile(elements):
    f,w,e,g = (x in elements for x in (1,2,3,4))
    return Profile((1.12 if f else 1)*(1.03 if f and w else 1),
        (1.10 if g else 1)*(1.03 if f and g else 1),
        (1.08 if w else 1)*(1.03 if w and g else 1),
        (.10 if g else .06) if e else 0,
        (.18 if e else .12) if w else 0,
        (.12 if e else .08) if f else 0,
        (.12 if g else .08) if e else 0,
        .02 if e else 0, .04 if g else 0)

def cost(base, fusion):
    return round(base*(1.25 if fusion else .75))

RECIPES=[(x,) for x in (1,2,3,4)]+list(combinations((1,2,3,4),2))
BURN_DURATION=1.2
SLOW_DURATION=.65
STUN_COOLDOWN=1.0
