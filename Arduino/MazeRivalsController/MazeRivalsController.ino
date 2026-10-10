// ============================================================
// Maze Rivals - Firmware Controller Arduino
// ============================================================
// Satu file untuk kedua controller.
// GANTI NILAI PLAYER_ID SEBELUM UPLOAD KE CONTROLLER KEDUA.
// ============================================================

// >>> UBAH NILAI INI: 1 untuk Player 1, 2 untuk Player 2 <<<
const int PLAYER_ID = 1;

// ============================================================
// TABEL PIN
// ============================================================
// Fungsi           | Pin  | Catatan
// -----------------+------+----------------------------------
// Joystick VRx     | A0   | Analog 0..1023, netral ~512
// Joystick VRy     | A1   | Analog 0..1023, netral ~512
// Joystick SW      | D2   | INPUT_PULLUP, ditekan = LOW
// Tombol Skill     | D3   | INPUT_PULLUP, ditekan = LOW
// LED Hijau (Meja) | D5   | Lewat resistor 220Ω
// LED Merah (Bola) | D6   | Lewat resistor 220Ω
// MPU6050 SDA      | A4   | I2C
// MPU6050 SCL      | A5   | I2C
// ============================================================

#include <Wire.h>

// --- Pin ---
const int PIN_JOY_X   = A0;
const int PIN_JOY_Y   = A1;
const int PIN_JOY_SW  = 2;
const int PIN_SKILL   = 3;
const int PIN_LED_G   = 5;
const int PIN_LED_R   = 6;

// --- MPU6050 ---
int MPU_ADDR          = 0x68;
const float FILTER_A  = 0.8;  // faktor low-pass (lama)
const float FILTER_B  = 0.2;  // faktor low-pass (baru)

// --- Timing ---
const unsigned long SEND_INTERVAL = 16;  // ~60 fps (milidetik)
const unsigned long DEBOUNCE_MS   = 30;

// --- State MPU ---
bool mpuOk = false;
float pitch = 0.0;
float roll  = 0.0;

// --- State tombol (debounce) ---
bool skillState    = false;
bool swState       = false;
unsigned long skillLastChange = 0;
unsigned long swLastChange    = 0;
bool skillReading  = false;
bool swReading     = false;

// --- Timing pengiriman ---
unsigned long lastSendTime = 0;

// --- State LED ---
// 0 = mati, 'T' = hijau, 'B' = merah
char ledMode = 0;

// --- Kedip identifikasi (non-blocking) ---
bool blinkActive       = false;
int  blinkTotal        = 0;     // total kedipan = PLAYER_ID
int  blinkCount        = 0;     // kedipan sudah dilakukan
bool blinkLedOn        = false;
unsigned long blinkTimer = 0;
const unsigned long BLINK_ON_MS  = 200;
const unsigned long BLINK_OFF_MS = 200;
const unsigned long BLINK_DONE_PAUSE = 500;  // jeda sebelum kembali ke mode LED sebelumnya

// ============================================================
// SETUP
// ============================================================
void setup() {
  Serial.begin(115200);

  pinMode(PIN_JOY_SW, INPUT_PULLUP);
  pinMode(PIN_SKILL,  INPUT_PULLUP);
  pinMode(PIN_LED_G,  OUTPUT);
  pinMode(PIN_LED_R,  OUTPUT);

  digitalWrite(PIN_LED_G, LOW);
  digitalWrite(PIN_LED_R, LOW);

  Wire.begin();
  delay(100);  // tunggu MPU6050 siap
  mpuOk = initMPU();

  // Kirim HELLO setelah MPU siap
  Serial.print(F("HELLO,"));
  Serial.println(PLAYER_ID);
  Serial.print(F("MPU:"));
  Serial.println(mpuOk ? F("OK") : F("FAIL"));
}

// ============================================================
// LOOP UTAMA
// ============================================================
void loop() {
  unsigned long now = millis();

  // --- Baca perintah dari Unity ---
  readCommands();

  // --- Update kedip identifikasi ---
  updateBlink(now);

  // --- Baca sensor dan kirim data ---
  if (now - lastSendTime >= SEND_INTERVAL) {
    lastSendTime = now;

    // Baca MPU6050
    if (mpuOk) {
      readMPU();
    }

    // Baca joystick
    int joyX = analogRead(PIN_JOY_X);
    int joyY = analogRead(PIN_JOY_Y);

    // Baca tombol dengan debounce
    updateButton(PIN_SKILL, skillState, skillReading, skillLastChange, now);
    updateButton(PIN_JOY_SW, swState, swReading, swLastChange, now);

    // Kirim data: D,<id>,<pitch>,<roll>,<joyX>,<joyY>,<skill>,<sw>
    Serial.print(F("D,"));
    Serial.print(PLAYER_ID);
    Serial.print(',');
    Serial.print(pitch, 1);
    Serial.print(',');
    Serial.print(roll, 1);
    Serial.print(',');
    Serial.print(joyX);
    Serial.print(',');
    Serial.print(joyY);
    Serial.print(',');
    Serial.print(skillState ? 1 : 0);
    Serial.print(',');
    Serial.println(swState ? 1 : 0);
  }
}

// ============================================================
// MPU6050
// ============================================================
bool initMPU() {
  // Coba kedua alamat: 0x68 (AD0=LOW) dan 0x69 (AD0=HIGH)
  for (int addr = 0x68; addr <= 0x69; addr++) {
    Wire.beginTransmission(addr);
    Wire.write(0x6B);
    Wire.write(0);  // bangunkan MPU6050
    byte err = Wire.endTransmission();
    if (err == 0) {
      // Berhasil terhubung, update alamat jika perlu
      MPU_ADDR = addr;
      delay(50);  // tunggu MPU bangun

      // Verifikasi: coba baca WHO_AM_I (register 0x75)
      Wire.beginTransmission(addr);
      Wire.write(0x75);
      Wire.endTransmission(false);
      Wire.requestFrom(addr, 1);
      if (Wire.available() >= 1) {
        byte whoami = Wire.read();
        Serial.print(F("WHO_AM_I=0x"));
        Serial.println(whoami, HEX);
      }

      return true;  // koneksi I2C berhasil = MPU ada
    }
  }
  return false;
}

void readMPU() {
  // Baca 6 byte accelerometer dari register 0x3B
  Wire.beginTransmission(MPU_ADDR);
  Wire.write(0x3B);
  Wire.endTransmission(false);
  Wire.requestFrom(MPU_ADDR, 6);

  if (Wire.available() < 6) return;

  // Baca high lalu low secara terpisah (aman)
  byte axH = Wire.read();
  byte axL = Wire.read();
  byte ayH = Wire.read();
  byte ayL = Wire.read();
  byte azH = Wire.read();
  byte azL = Wire.read();

  int16_t ax = (int16_t)((axH << 8) | axL);
  int16_t ay = (int16_t)((ayH << 8) | ayL);
  int16_t az = (int16_t)((azH << 8) | azL);

  // Hitung sudut dalam derajat
  float newRoll  = atan2((float)ay, (float)az) * 57.2958;
  float newPitch = atan2(-(float)ax, sqrt((float)ay * ay + (float)az * az)) * 57.2958;

  // Low-pass filter
  roll  = roll  * FILTER_A + newRoll  * FILTER_B;
  pitch = pitch * FILTER_A + newPitch * FILTER_B;
}

// ============================================================
// TOMBOL (debounce sederhana)
// ============================================================
void updateButton(int pin, bool &state, bool &reading, unsigned long &lastChange, unsigned long now) {
  bool raw = (digitalRead(pin) == LOW);  // INPUT_PULLUP: ditekan = LOW

  if (raw != reading) {
    reading = raw;
    lastChange = now;
  }

  if ((now - lastChange) >= DEBOUNCE_MS) {
    state = reading;
  }
}

// ============================================================
// PERINTAH DARI UNITY
// ============================================================
void readCommands() {
  while (Serial.available() > 0) {
    char c = Serial.read();

    switch (c) {
      case 'T':
        ledMode = 'T';
        if (!blinkActive) applyLedMode();
        break;

      case 'B':
        ledMode = 'B';
        if (!blinkActive) applyLedMode();
        break;

      case 'O':
        ledMode = 0;
        if (!blinkActive) applyLedMode();
        break;

      case 'I':
        startBlink();
        break;
    }
  }
}

// ============================================================
// LED
// ============================================================
void applyLedMode() {
  switch (ledMode) {
    case 'T':
      digitalWrite(PIN_LED_G, HIGH);
      digitalWrite(PIN_LED_R, LOW);
      break;
    case 'B':
      digitalWrite(PIN_LED_G, LOW);
      digitalWrite(PIN_LED_R, HIGH);
      break;
    default:
      digitalWrite(PIN_LED_G, LOW);
      digitalWrite(PIN_LED_R, LOW);
      break;
  }
}

// ============================================================
// KEDIP IDENTIFIKASI (non-blocking)
// Kedua LED berkedip sebanyak PLAYER_ID kali,
// lalu kembali ke mode LED sebelumnya.
// ============================================================
void startBlink() {
  blinkActive = true;
  blinkTotal  = PLAYER_ID;
  blinkCount  = 0;
  blinkLedOn  = true;
  blinkTimer  = millis();

  // Nyalakan kedua LED
  digitalWrite(PIN_LED_G, HIGH);
  digitalWrite(PIN_LED_R, HIGH);
}

void updateBlink(unsigned long now) {
  if (!blinkActive) return;

  if (blinkLedOn) {
    // LED sedang nyala, tunggu BLINK_ON_MS
    if (now - blinkTimer >= BLINK_ON_MS) {
      // Matikan LED
      digitalWrite(PIN_LED_G, LOW);
      digitalWrite(PIN_LED_R, LOW);
      blinkLedOn = false;
      blinkCount++;
      blinkTimer = now;
    }
  } else {
    // LED sedang mati
    if (blinkCount >= blinkTotal) {
      // Semua kedipan selesai, tunggu jeda lalu kembali ke mode normal
      if (now - blinkTimer >= BLINK_DONE_PAUSE) {
        blinkActive = false;
        applyLedMode();
      }
    } else {
      // Masih ada kedipan, tunggu BLINK_OFF_MS lalu nyalakan lagi
      if (now - blinkTimer >= BLINK_OFF_MS) {
        digitalWrite(PIN_LED_G, HIGH);
        digitalWrite(PIN_LED_R, HIGH);
        blinkLedOn = true;
        blinkTimer = now;
      }
    }
  }
}
