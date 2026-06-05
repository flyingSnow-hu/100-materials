from typing import Iterable, List, Sequence


Vec4 = Sequence[float]
Mat4 = Sequence[Sequence[float]]


def _validate_vec4(v: Iterable[float]) -> List[float]:
	vec = [float(x) for x in v]
	if len(vec) != 4:
		raise ValueError(f"vec4 must have 4 elements, got {len(vec)}")
	return vec


def _validate_mat4(m: Mat4) -> List[List[float]]:
	rows = [[float(x) for x in row] for row in m]
	if len(rows) != 4 or any(len(row) != 4 for row in rows):
		raise ValueError("mat4 must be a 4x4 matrix")
	return rows


def vec4_mul_mat4(v: Vec4, m: Mat4) -> List[float]:
	"""Row-vector multiply: result = v * M."""
	vec = _validate_vec4(v)
	mat = _validate_mat4(m)

	result = [0.0, 0.0, 0.0, 0.0]
	for j in range(4):
		result[j] = (
			vec[0] * mat[0][j]
			+ vec[1] * mat[1][j]
			+ vec[2] * mat[2][j]
			+ vec[3] * mat[3][j]
		)
	return result


def transpose_mat4(m: Mat4) -> List[List[float]]:
	mat = _validate_mat4(m)
	return [[mat[j][i] for j in range(4)] for i in range(4)]


def vec4_mul_mat4_transposed(v: Vec4, m: Mat4) -> List[float]:
	"""Row-vector multiply with transposed matrix: result = v * M^T."""
	mt = transpose_mat4(m)
	return vec4_mul_mat4(v, mt)


def mat4_mul_vec4(m: Mat4, v: Vec4) -> List[float]:
	"""Column-vector multiply: result = M * v."""
	mat = _validate_mat4(m)
	vec = _validate_vec4(v)

	result = [0.0, 0.0, 0.0, 0.0]
	for i in range(4):
		result[i] = (
			mat[i][0] * vec[0]
			+ mat[i][1] * vec[1]
			+ mat[i][2] * vec[2]
			+ mat[i][3] * vec[3]
		)
	return result


def mat4_transposed_mul_vec4(m: Mat4, v: Vec4) -> List[float]:
	"""Column-vector multiply with transposed matrix: result = M^T * v."""
	mt = transpose_mat4(m)
	return mat4_mul_vec4(mt, v)


if __name__ == "__main__":
	v = [0.5, 0, 0, 1]
	m = [
		[0.0134825, 0, 0.0232024, 0.3842773],
		[-0.0355482, 0.0344987, 0.0206563, 0.550293],
		[0.0248158, 0.0342047, -0.0144199, 0.4281882],
		[0, 0, 0, 1],
	]

	row_mul = vec4_mul_mat4(v, m)
	row_mul_t = vec4_mul_mat4_transposed(v, m)
	col_mul = mat4_mul_vec4(m, v)
	col_mul_t = mat4_transposed_mul_vec4(m, v)
	mt = transpose_mat4(m)

	print("v      =", v)
	print("M      =", m)
	print("M^T    =", mt)
	print("row: v * M   =", row_mul)
	print("row: v * M^T =", row_mul_t)
	print("col: M * v   =", col_mul)
	print("col: M^T * v =", col_mul_t)
