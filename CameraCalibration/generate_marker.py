from pathlib import Path
import cv2
import numpy as np

# ===== 設定 =====
OUT_IMAGE = Path("charuco_board_ipad.png")
DICT_ID = cv2.aruco.DICT_4X4_50
SQUARES_X = 5  # 横方向のマス数
SQUARES_Y = 7  # 縦方向のマス数

# 2019年頃 iPad の画面仕様（横向き想定）
# - iPad 第7世代 (10.2"): (2160, 1620), PPI = 264
# - iPad Air 第3世代 (10.5"): (2224, 1668), PPI = 264
# - iPad mini 第5世代 (7.9"): (2048, 1536), PPI = 326
SCREEN_SIZE_PX = ( 1620,2160)  # (width_px, height_px)
PPI = 264.0

MIN_MARGIN_MM = 3.0  # 画面端の最小余白 (mm)
MARKER_RATIO = 0.72  # 1マスに対するマーカー一辺の比率（0.7〜0.75 目安）

screen_w, screen_h = SCREEN_SIZE_PX
mm_to_px = PPI / 25.4
px_to_mm = 25.4 / PPI
margin_px = max(1, int(round(MIN_MARGIN_MM * mm_to_px)))

# 余白を引いた描画可能領域から、1マスの最大サイズ (mm) を算出
avail_w_px = screen_w - margin_px * 2
avail_h_px = screen_h - margin_px * 2
max_square_px = min(avail_w_px / SQUARES_X, avail_h_px / SQUARES_Y)
square_length_mm = max_square_px * px_to_mm
marker_length_mm = square_length_mm * MARKER_RATIO

board_w_px = int(round(SQUARES_X * square_length_mm * mm_to_px))
board_h_px = int(round(SQUARES_Y * square_length_mm * mm_to_px))

dictionary = cv2.aruco.getPredefinedDictionary(DICT_ID)
board = cv2.aruco.CharucoBoard((SQUARES_X, SQUARES_Y), square_length_mm, marker_length_mm, dictionary)

# board_img 自体に余白を入れず、画面中央に配置する
img = np.full((screen_h, screen_w), 255, dtype=np.uint8)
board_img = board.generateImage((board_w_px, board_h_px), marginSize=0)

y0 = (screen_h - board_img.shape[0]) // 2
x0 = (screen_w - board_img.shape[1]) // 2
h = min(board_img.shape[0], screen_h - y0)
w = min(board_img.shape[1], screen_w - x0)
img[y0 : y0 + h, x0 : x0 + w] = board_img[:h, :w]

cv2.imwrite(str(OUT_IMAGE), img)
print(f"書き出し完了: {OUT_IMAGE.resolve()}")
print(f"ボードサイズ: {board_w_px}x{board_h_px} px")
print(f"実寸（キャリブレーション設定用）: SQUARE_LENGTH_MM = {square_length_mm:.3f}, MARKER_LENGTH_MM = {marker_length_mm:.3f}")