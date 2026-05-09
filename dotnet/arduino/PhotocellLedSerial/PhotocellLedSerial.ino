const int ledPin = 11;
const int photocellPin = A0;
const int onboardLedPin = LED_BUILTIN;

String input;

void setup() {
  pinMode(ledPin, OUTPUT);
  digitalWrite(ledPin, LOW);
  pinMode(onboardLedPin, OUTPUT);
  digitalWrite(onboardLedPin, LOW);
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
    Serial.println("LED:ON");
    return;
  }

  if (command == "LED OFF") {
    digitalWrite(ledPin, LOW);
    Serial.println("LED:OFF");
    return;
  }

  Serial.print("ERR:");
  Serial.println(command);
}
