import time
import cv2
import numpy as np

CAMERA_INDEX = 0
DICT_ID = cv2.aruco.DICT_4X4_50
SQUARES_X = 5
SQUARES_Y = 7
SQUARE_LENGTH_MM = 29.8807
MARKER_LENGTH_MM = 21.5141

MIN_CORNERS = 6       # 1フレームあたりの最低コーナー数（4未満だと不安定になりやすい）
MIN_MOVE_PX = 25.0    # 直前の取得フレームからコーナーが最低これ以上動いていたら採用
INTERVAL_SEC = 1.0
MAX_SAMPLES = 20

dictionary = cv2.aruco.getPredefinedDictionary(DICT_ID)
board = cv2.aruco.CharucoBoard((SQUARES_X, SQUARES_Y), SQUARE_LENGTH_MM, MARKER_LENGTH_MM, dictionary)
detector = cv2.aruco.CharucoDetector(board)

corners_list, ids_list = [], []
prev_mean_pt = None
img_size = None
last_grab_time = 0.0

cap = cv2.VideoCapture(CAMERA_INDEX)
while True:
    ret, frame = cap.read()
    if not ret:
        break

    gray = cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
    img_size = (gray.shape[1], gray.shape[0])
    c_corners, c_ids, _, _ = detector.detectBoard(gray)

    vis = frame.copy()
    detected_count = 0 if c_ids is None else len(c_ids)
    if c_corners is not None and detected_count > 0:
        cv2.aruco.drawDetectedCornersCharuco(vis, c_corners, c_ids)

    mean_pt = c_corners.reshape(-1, 2).mean(axis=0) if (c_corners is not None and detected_count > 0) else None
    moved_enough = True
    if prev_mean_pt is not None and mean_pt is not None:
        moved_enough = np.linalg.norm(mean_pt - prev_mean_pt) >= MIN_MOVE_PX

    now = time.monotonic()
    can_grab = (
        detected_count >= MIN_CORNERS
        and moved_enough
        and (now - last_grab_time) >= INTERVAL_SEC
    )

    if can_grab:
        corners_list.append(c_corners)
        ids_list.append(c_ids)
        prev_mean_pt = mean_pt
        last_grab_time = now
        print(f"grabbed: {len(ids_list)}/{MAX_SAMPLES} (corners: {detected_count})")
        if len(ids_list) >= MAX_SAMPLES:
            break

    status_color = (0, 220, 0) if detected_count >= MIN_CORNERS else (0, 140, 255)
    cv2.putText(
        vis,
        f"Samples: {len(ids_list)}/{MAX_SAMPLES} | Corners: {detected_count} | 'q': quit",
        (12, 28),
        cv2.FONT_HERSHEY_SIMPLEX,
        0.7,
        status_color,
        2,
    )
    cv2.imshow("Auto Calibrate (20 samples)", vis)
    if (cv2.waitKey(1) & 0xFF) == ord("q"):
        break

cap.release()
cv2.destroyAllWindows()

obj_pts, img_pts = [], []
for c, i in zip(corners_list, ids_list):
    if i is None or len(i) < MIN_CORNERS:
        continue
    o, p = board.matchImagePoints(c, i)
    if o is not None and p is not None and len(o) >= MIN_CORNERS:
        obj_pts.append(o)
        img_pts.append(p)

if len(obj_pts) < 6 or img_size is None:
    raise RuntimeError(
        f"キャリブレーションに必要な有効フレームが足りません（有効数: {len(obj_pts)}）。"
        "ボードの角度や位置を変えながら撮影してください。"
    )

rms, mtx, dist, _, _ = cv2.calibrateCamera(obj_pts, img_pts, img_size, None, None)

print(f"rms: {rms:.4f}")
print(f"camera_matrix:\n{mtx}")
print(f"dist_coeffs:\n{dist.ravel()}")