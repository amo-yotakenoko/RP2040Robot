from machine import Pin, PWM
import _thread
import time

class Servo:
    # 無操作タイムアウト時間 (ミリ秒) : 指令が途絶えてから脱力するまでの時間 (例: 1000ms = 1秒)
    IDLE_TIMEOUT_MS = 1000

    def __init__(self, pin_number):
        self.pin = Pin(pin_number)
        self.pwm = PWM(self.pin)
        self.pwm.freq(50)
        self.now_angle = 90.0
        self.target_angle = 90.0
        self.enable = True
        self.last_command_time = time.ticks_ms()
        self.lock = _thread.allocate_lock()
        
        self.duty_min = 1638  # 約0.5ms (0度)
        self.duty_max = 8192  # 約2.5ms (180度)
        self.mapped_margin = 0

        # # ASV-15-Aの場合の例
        # self.duty_max = 7864 
        # self.mapped_margin = 10

        self.apply_pwm(self.now_angle)

    def set_servo_angle(self, target_angle):
        self.lock.acquire()
        try:
            # 0〜180度に安全クランプ
            clamped_angle = max(0.0, min(180.0, float(target_angle)))
            # 既に同じ角度が目標になっている場合は、再送されても何もしない。
            # 入力値ではなく、正規化後の既存目標値と比較する。
            if clamped_angle == self.target_angle:
                return
                
            self.target_angle = clamped_angle



            # 指令を受信した時刻を更新（連続して同じ角度が来ても操作中と判定）
            self.last_command_time = time.ticks_ms()

            # 脱力状態であればPWMを再初期化して復帰
            if not self.enable:
                self.pwm.init()
                self.pwm.freq(50)
                self.enable = True
        finally:
            self.lock.release()

    def get_angle(self):
        self.lock.acquire()
        try:
            return self.now_angle
        finally:
            self.lock.release()

    def update(self):
        self.lock.acquire()
        try:
            target = self.target_angle
            now = self.now_angle
            enable = self.enable
            last_cmd = self.last_command_time
        finally:
            self.lock.release()

        # すでに脱力している場合は何もしない
        if not enable:
            return

        diff = target - now

        # 目標角度へスムーズに比例補間
        if abs(diff) < 0.05:
            now = target
        else:
            delta = max(-0.5, min(0.5, diff * 0.02))
            now += delta

        self.lock.acquire()
        try:
            self.now_angle = now
        finally:
            self.lock.release()

        # PWMパルスを出力
        self.apply_pwm(now)

        # 目標に到達しており、かつ最後の指令からタイムアウト時間を経過したら脱力
        if abs(diff) < 0.05:
            elapsed = time.ticks_diff(time.ticks_ms(), last_cmd)
            if elapsed > self.IDLE_TIMEOUT_MS:
                self.pwm.duty_u16(0)
                self.pwm.deinit()
                self.lock.acquire()
                try:
                    self.enable = False
                finally:
                    self.lock.release()
                # print("サーボ脱力")

    def apply_pwm(self, angle):
        mapped = int(angle * (180 - self.mapped_margin) / 180 + self.mapped_margin)
        duty = int(self.duty_min + (mapped / 180.0) * (self.duty_max - self.duty_min))
        self.pwm.duty_u16(duty)


def servo_loop(servos):
    while True:
        for servo in servos:
            servo.update()
        time.sleep_ms(1)
