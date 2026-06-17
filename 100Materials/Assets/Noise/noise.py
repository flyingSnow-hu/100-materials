import random
from pathlib import Path

import numpy as np
from PIL import Image


def _fade(t: np.ndarray) -> np.ndarray:
	# Ken Perlin's fade function for smooth interpolation.
	return t * t * t * (t * (t * 6 - 15) + 10)


def _lerp(a: np.ndarray, b: np.ndarray, t: np.ndarray) -> np.ndarray:
	return a + t * (b - a)


def _grad(hash_values: np.ndarray, x: np.ndarray, y: np.ndarray) -> np.ndarray:
	# 8 gradient directions for 2D Perlin noise.
	h = hash_values & 7
	u = np.where(h < 4, x, y)
	v = np.where(h < 4, y, x)
	return np.where((h & 1) == 0, u, -u) + np.where((h & 2) == 0, v, -v)


def _normalize_to_unit(arr: np.ndarray) -> np.ndarray:
	arr_min = arr.min()
	arr_max = arr.max()
	range_value = arr_max - arr_min
	if range_value == 0:
		return np.zeros_like(arr, dtype=np.float32)
	return ((arr - arr_min) / range_value).astype(np.float32)


def perlin_2d(width: int, height: int, scale: float = 8.0, seed: int = 42) -> np.ndarray:
	random.seed(seed)
	p = list(range(256))
	random.shuffle(p)
	p = np.array(p + p, dtype=np.int32)

	# Build sampling grid in Perlin space.
	x = np.linspace(0, scale, width, endpoint=False)
	y = np.linspace(0, scale, height, endpoint=False)
	xv, yv = np.meshgrid(x, y)

	xi = np.floor(xv).astype(np.int32) & 255
	yi = np.floor(yv).astype(np.int32) & 255

	xf = xv - np.floor(xv)
	yf = yv - np.floor(yv)

	u = _fade(xf)
	v = _fade(yf)

	aa = p[p[xi] + yi]
	ab = p[p[xi] + yi + 1]
	ba = p[p[xi + 1] + yi]
	bb = p[p[xi + 1] + yi + 1]

	x1 = _lerp(_grad(aa, xf, yf), _grad(ba, xf - 1, yf), u)
	x2 = _lerp(_grad(ab, xf, yf - 1), _grad(bb, xf - 1, yf - 1), u)
	noise = _lerp(x1, x2, v)

	# Normalize to [0, 1], guaranteeing max value reaches exactly 1.
	return _normalize_to_unit(noise)


def generate_noise_texture(width: int = 256, height: int = 256, output: str = "noise_rgb.png") -> Path:
	r = np.random.random((height, width)).astype(np.float32)
	r = _normalize_to_unit(r)
	g = perlin_2d(width, height, scale=8.0, seed=42)
	b = perlin_2d(width, height, scale=8.0, seed=1337)
	r_u8 = np.rint(r * 255.0).astype(np.uint8)
	g_u8 = np.rint(g * 255.0).astype(np.uint8)
	b_u8 = np.rint(b * 255.0).astype(np.uint8)

	rgb = np.stack([r_u8, g_u8, b_u8], axis=-1)
	image = Image.fromarray(rgb, mode="RGB")

	base_dir = Path(__file__).resolve().parent
	output_path = Path(output)
	if not output_path.is_absolute():
		output_path = base_dir / output_path
	output_path = output_path.resolve()
	image.save(output_path)
	return output_path


if __name__ == "__main__":
	path = generate_noise_texture(256, 256, "noise_rgb_256.png")
	print(f"Saved: {path}")
