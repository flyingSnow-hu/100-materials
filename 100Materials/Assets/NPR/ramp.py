from PIL import Image

def create_ramp(width=512, height=2, left_color=(20, 20, 20), right_color=(255, 255, 255), filename="Ramp.png"):
    """
    生成一张水平渐变纹理。
    width: 纹理宽度（建议 256 或 512）
    height: 纹理高度（通常 2 或 4）
    left_color: 左侧颜色（暗部），RGB 三元组，0-255
    right_color: 右侧颜色（亮部），RGB 三元组，0-255
    filename: 保存的文件名
    """
    img = Image.new("RGB", (width, height))
    for x in range(width):
        t = x / (width - 1)  # 0 到 1 之间
        r = int(left_color[0] + (right_color[0] - left_color[0]) * t)
        g = int(left_color[1] + (right_color[1] - left_color[1]) * t)
        b = int(left_color[2] + (right_color[2] - left_color[2]) * t)
        for y in range(height):
            img.putpixel((x, y), (r, g, b))
    img.save(filename)
    print(f"Ramp texture saved as {filename}")

# 示例：生成一张 512x2 的渐变图，左暗蓝，右暖黄
create_ramp()

# 你也可以尝试其他风格，比如卡通硬边渐变（多段色阶）
def create_stepped_ramp(width=512, height=2, colors=None, filename="SteppedRamp.png"):
    """
    生成多段色阶的 ramp。
    colors: 颜色列表，每项为 (R, G, B)。列表会被均分到宽度上。
    """
    if colors is None:
        colors = [(20, 20, 20), (80, 80, 80), (150, 150, 150), (255, 255, 255)]

    if len(colors) < 1:
        raise ValueError("colors 至少需要包含一种颜色")

    img = Image.new("RGB", (width, height))
    segment_width = max(1, width // len(colors))
    for i, color in enumerate(colors):
        start_x = i * segment_width
        end_x = (i + 1) * segment_width if i < len(colors) - 1 else width
        for x in range(start_x, end_x):
            for y in range(height):
                img.putpixel((x, y), color)
    img.save(filename)
    print(f"Stepped ramp saved as {filename}")

# 取消注释下面一行来生成多段硬边 ramp（如果需要）
create_stepped_ramp()