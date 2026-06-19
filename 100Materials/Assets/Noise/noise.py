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


def perlin_2d_tileable(
	width: int,
	height: int,
	period_x: int = 8,
	period_y: int = 8,
	seed: int = 42,
) -> np.ndarray:
	# Generate periodic Perlin noise so left/right and top/bottom are seamless.
	period_x = max(1, int(period_x))
	period_y = max(1, int(period_y))

	rng = random.Random(seed)
	p = list(range(256))
	rng.shuffle(p)
	p = np.array(p, dtype=np.int32)

	x = np.linspace(0, period_x, width, endpoint=False)
	y = np.linspace(0, period_y, height, endpoint=False)
	xv, yv = np.meshgrid(x, y)

	x0 = np.floor(xv).astype(np.int32)
	y0 = np.floor(yv).astype(np.int32)
	x1 = x0 + 1
	y1 = y0 + 1

	xf = xv - x0
	yf = yv - y0

	# Wrap lattice coordinates by period to make the function tileable.
	x0 = (x0 % period_x) & 255
	y0 = (y0 % period_y) & 255
	x1 = (x1 % period_x) & 255
	y1 = (y1 % period_y) & 255

	u = _fade(xf)
	v = _fade(yf)

	aa = p[(p[x0] + y0) & 255]
	ab = p[(p[x0] + y1) & 255]
	ba = p[(p[x1] + y0) & 255]
	bb = p[(p[x1] + y1) & 255]

	x_lerp_0 = _lerp(_grad(aa, xf, yf), _grad(ba, xf - 1.0, yf), u)
	x_lerp_1 = _lerp(_grad(ab, xf, yf - 1.0), _grad(bb, xf - 1.0, yf - 1.0), u)
	noise = _lerp(x_lerp_0, x_lerp_1, v)

	return _normalize_to_unit(noise)


def generate_noise_texture(width: int = 1024, height: int = 1024, output: str = "noise_rgb.png") -> Path:
	r = np.random.random((height, width)).astype(np.float32)
	r = _normalize_to_unit(r)
	g = perlin_2d_tileable(width, height, period_x=5, period_y=5, seed=42)
	b = perlin_2d_tileable(width, height, period_x=16, period_y=16, seed=1337)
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
	path = generate_noise_texture(1024, 1024, "noise_rgb_1024.png")
	print(f"Saved: {path}")
