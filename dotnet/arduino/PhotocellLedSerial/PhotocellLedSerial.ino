const int ledPin = 11;
const int photocellPin = A0;
const int onboardLedPin = LED_BUILTIN;
const int moodPins[] = {10, 9, 8, 7, 6, 5, 4, 3};
const int moodPinCount = sizeof(moodPins) / sizeof(moodPins[0]);
const int pwmMoodPins[] = {10, 9, 6, 5, 3};
const int pwmMoodPinCount = sizeof(pwmMoodPins) / sizeof(pwmMoodPins[0]);
const int moodStepMs = 120;
enum OverlayMode {
  OVERLAY_NONE,
  OVERLAY_VARIABLE,
  OVERLAY_SPARKLE
};

OverlayMode overlayMode = OVERLAY_NONE;
int variableOverlayStart = 0;
int variableOverlayWidth = 1;
int variableOverlayDirection = 1;

String input;

void setup() {
  pinMode(ledPin, OUTPUT);
  digitalWrite(ledPin, LOW);
  pinMode(onboardLedPin, OUTPUT);
  digitalWrite(onboardLedPin, LOW);
  for (int index = 0; index < moodPinCount; index++) {
    pinMode(moodPins[index], OUTPUT);
    digitalWrite(moodPins[index], LOW);
  }
  Serial.begin(115200);
  Serial.println("READY");
}

void loop() {
  while (Serial.available() > 0) {
    const char ch = (char)Serial.read();
    if (ch == '\n' || ch == '\r') {
      if (input.length() > 0) {
        handleCommand(input);
        input = "";
      }
    } else {
      input += ch;
    }
  }
}

void handleCommand(String command) {
  command.trim();
  command.toUpperCase();

  if (command == "READ") {
    const int value = analogRead(photocellPin);
    Serial.print("PHOTOCELL:");
    Serial.println(value);
    return;
  }

  if (command == "LED ON") {
    digitalWrite(ledPin, HIGH);
    if (overlayMode == OVERLAY_VARIABLE) {
      advanceVariableOverlay();
    } else if (overlayMode == OVERLAY_SPARKLE) {
      clearMoodPins();
    }
    Serial.println("LED:ON");
    return;
  }

  if (command == "LED OFF") {
    digitalWrite(ledPin, LOW);
    if (overlayMode == OVERLAY_VARIABLE) {
      advanceVariableOverlay();
    } else if (overlayMode == OVERLAY_SPARKLE) {
      advanceSparkleOverlay();
    }
    Serial.println("LED:OFF");
    return;
  }

  if (command == "OVERLAY VARIABLE ON") {
    overlayMode = OVERLAY_VARIABLE;
    variableOverlayStart = 0;
    variableOverlayWidth = 1;
    variableOverlayDirection = 1;
    clearMoodPins();
    Serial.println("OVERLAY:VARIABLE:ON");
    return;
  }

  if (command == "OVERLAY VARIABLE OFF") {
    if (overlayMode == OVERLAY_VARIABLE) {
      overlayMode = OVERLAY_NONE;
    }
    clearMoodPins();
    Serial.println("OVERLAY:VARIABLE:OFF");
    return;
  }

  if (command == "OVERLAY SPARKLE ON") {
    overlayMode = OVERLAY_SPARKLE;
    clearMoodPins();
    Serial.println("OVERLAY:SPARKLE:ON");
    return;
  }

  if (command == "OVERLAY SPARKLE OFF") {
    if (overlayMode == OVERLAY_SPARKLE) {
      overlayMode = OVERLAY_NONE;
    }
    clearMoodPins();
    Serial.println("OVERLAY:SPARKLE:OFF");
    return;
  }

  if (command == "MOOD") {
    runMoodCascade();
    Serial.println("MOOD:OK");
    return;
  }

  if (command == "MOOD HAPPY") {
    runMoodHappy();
    Serial.println("MOOD:HAPPY:OK");
    return;
  }

  if (command == "MOOD SAD") {
    runMoodSad();
    Serial.println("MOOD:SAD:OK");
    return;
  }

  if (command == "MOOD DESPONDENT") {
    runMoodDespondent();
    Serial.println("MOOD:DESPONDENT:OK");
    return;
  }

  if (command == "MOOD ANGRY") {
    runMoodAngry();
    Serial.println("MOOD:ANGRY:OK");
    return;
  }

  if (command == "MOOD MEDITATIVE") {
    runMoodMeditative();
    Serial.println("MOOD:MEDITATIVE:OK");
    return;
  }

  Serial.print("ERR:");
  Serial.println(command);
}

void runMoodCascade() {
  clearMoodPins();

  for (int index = 0; index < moodPinCount; index++) {
    digitalWrite(moodPins[index], HIGH);
    delay(moodStepMs);
    digitalWrite(moodPins[index], LOW);
  }

  clearMoodPins();
}

void runMoodHappy() {
  clearMoodPins();

  for (int pass = 0; pass < 3; pass++) {
    for (int index = 0; index < moodPinCount; index++) {
      pulseMoodPin(index, 70);
    }
    for (int index = moodPinCount - 2; index > 0; index--) {
      pulseMoodPin(index, 70);
    }
  }

  clearMoodPins();
}

void runMoodSad() {
  clearMoodPins();

  for (int pass = 0; pass < 2; pass++) {
    for (int index = 0; index < moodPinCount; index++) {
      digitalWrite(moodPins[index], HIGH);
      delay(240);
      digitalWrite(moodPins[index], LOW);
      delay(120);
    }
    delay(500);
  }

  clearMoodPins();
}

void runMoodDespondent() {
  clearMoodPins();

  for (int index = 0; index < moodPinCount; index++) {
    digitalWrite(moodPins[index], HIGH);
    delay(160);
    digitalWrite(moodPins[index], LOW);
    delay(340);
  }

  delay(900);
  clearMoodPins();
}

void runMoodAngry() {
  clearMoodPins();

  for (int burst = 0; burst < 3; burst++) {
    for (int index = 0; index < moodPinCount; index++) {
      pulseMoodPin(index, 35);
    }
    for (int index = moodPinCount - 1; index >= 0; index--) {
      pulseMoodPin(index, 35);
    }
    flashAllMoodPins(2, 45);
  }

  clearMoodPins();
}

void runMoodMeditative() {
  clearMoodPins();

  for (int cycle = 0; cycle < 2; cycle++) {
    for (int level = 8; level <= 180; level += 4) {
      writeMoodPwm(level);
      delay(40);
    }

    for (int level = 180; level >= 8; level -= 4) {
      writeMoodPwm(level);
      delay(45);
    }

    delay(160);
  }

  clearMoodPins();
}

void pulseMoodPin(int index, int onMs) {
  digitalWrite(moodPins[index], HIGH);
  delay(onMs);
  digitalWrite(moodPins[index], LOW);
}

void lightMoodWindow(int start, int width) {
  clearMoodPins();
  for (int index = start; index < start + width; index++) {
    digitalWrite(moodPins[index], HIGH);
  }
}

void advanceVariableOverlay() {
  lightMoodWindow(variableOverlayStart, variableOverlayWidth);

  variableOverlayStart += variableOverlayDirection;
  if (variableOverlayStart < 0 || variableOverlayStart > moodPinCount - variableOverlayWidth) {
    variableOverlayDirection *= -1;
    variableOverlayStart += variableOverlayDirection * 2;
    variableOverlayWidth++;
    if (variableOverlayWidth > 4) {
      variableOverlayWidth = 1;
    }
    if (variableOverlayStart > moodPinCount - variableOverlayWidth) {
      variableOverlayStart = moodPinCount - variableOverlayWidth;
    }
    if (variableOverlayStart < 0) {
      variableOverlayStart = 0;
    }
  }
}

void advanceSparkleOverlay() {
  clearMoodPins();

  for (int sparkle = 0; sparkle < 3; sparkle++) {
    const int index = random(0, moodPinCount);
    digitalWrite(moodPins[index], HIGH);
  }
}

void flashAllMoodPins(int flashes, int onMs) {
  for (int flash = 0; flash < flashes; flash++) {
    for (int index = 0; index < moodPinCount; index++) {
      digitalWrite(moodPins[index], HIGH);
    }
    delay(onMs);
    clearMoodPins();
    delay(onMs);
  }
}

void writeMoodPwm(int level) {
  clearMoodPins();
  for (int index = 0; index < pwmMoodPinCount; index++) {
    analogWrite(pwmMoodPins[index], level);
  }
}

void clearMoodPins() {
  for (int index = 0; index < moodPinCount; index++) {
    analogWrite(moodPins[index], 0);
    digitalWrite(moodPins[index], LOW);
  }
}
