
def hex_to_rgb(hex_str: str) -> tuple:
    b = int(hex_str, 16)
    return ((b / 255.0) ** 2.2) * 2 - 1

def rgb_to_linear(rgb_str: str) -> tuple:
    # 移除可能的#
    rgb_str = rgb_str.lstrip('#')
    # 解析R,G,B分量
    r = hex_to_rgb(rgb_str[0:2])
    g = hex_to_rgb(rgb_str[2:4])
    b = hex_to_rgb(rgb_str[4:6])

    return (r, g, b)

def dot_product(a: tuple, b: tuple) -> float:
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]

def sinTheta(a:tuple, b:tuple) -> float:
    dot = dot_product(a, b)
    return (1 - dot * dot) ** 0.5

def length(v: tuple) -> float:
    return (v[0] ** 2 + v[1] ** 2 + v[2] ** 2) ** 0.5

binormal = rgb_to_linear('#bbf685')
normal = rgb_to_linear('#bb8849')
halfDir = rgb_to_linear('#bae657')


if __name__ == '__main__':
    print(binormal)
    print(normal)
    print(halfDir)
    print(dot_product(binormal, halfDir))
    print(length(binormal))
    print(length(halfDir))