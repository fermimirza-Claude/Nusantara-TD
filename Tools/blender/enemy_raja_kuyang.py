"""Raja Kuyang HD (boss, Kalimantan): kepala terbang bermahkota dengan untaian cahaya lebih banyak."""
import enemy_leak


def build():
    r = enemy_leak.build(king=True)
    r["dist"] = 2.7
    return r
