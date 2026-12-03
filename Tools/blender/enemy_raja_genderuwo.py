"""Raja Genderuwo HD (boss): genderuwo lebih gelap bermahkota, bertanduk, berjubah merah."""
import enemy_genderuwo


def build():
    r = enemy_genderuwo.build(king=True)
    r["dist"] = 3.2
    return r
