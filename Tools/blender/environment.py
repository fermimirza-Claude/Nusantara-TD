"""Pengalih kunci env_: env_lm_<landmark> -> landmarks.py, selain itu -> env_props.py."""
import env_props, landmarks


def build(name):
    return landmarks.build(name[3:]) if name.startswith("lm_") else env_props.build(name)
