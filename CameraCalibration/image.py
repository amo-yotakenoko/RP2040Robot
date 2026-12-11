from pathlib import Path
import cv2

out_dir = Path("calib_images")
out_dir.mkdir(exist_ok=True)
cap = cv2.VideoCapture(1)

idx = 0
while True:
    ret, frame = cap.read()
    if not ret:
        break
    cv2.imshow("Capture ('s': save, 'q': quit)", frame)
    key = cv2.waitKey(1) & 0xFF
    if key == ord("s"):
        cv2.imwrite(str(out_dir / f"{idx:03d}.png"), frame)
        print(f"saved: {idx:03d}.png")
        idx += 1
    elif key == ord("q"):
        break

cap.release()
cv2.destroyAllWindows()