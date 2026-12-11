from machine import Pin, PWM
import time
import math

# 16番から21番まで、計6個のサーボを定義
servo_pins = range(16, 22)
servos = [PWM(Pin(p)) for p in servo_pins]



def map_range(x, in_min, in_max, out_min, out_max):
  return int((x - in_min) * (out_max - out_min) / (in_max - in_min) + out_min)


# 角度をPWMデューティに変換して特定のサーボに送る関数
def set_servo_angle(servo_obj, angle):
    angle = map_range(angle, in_min=0, in_max=180, out_min=10, out_max=180)
    duty = int(1638 + (angle / 180) * (7864 - 1638))
    servo_obj.duty_u16(duty)

for i, s in enumerate(servos):
    s.freq(50)  # 50Hz
    set_servo_angle(s, 90)

for id in range(0,6):
    time.sleep(1)
    for i, s in enumerate(servos):
        s.freq(50)  # 50Hz
        set_servo_angle(s, 90)
    time.sleep(1)
    set_servo_angle(servos[id], 0)

# for s in servos:
#     set_servo_angle(s, 90)

print("Finished.")