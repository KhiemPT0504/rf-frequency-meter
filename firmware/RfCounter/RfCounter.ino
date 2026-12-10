// Arduino ESP32 core 3.x / ESP-IDF 5.x. Prototype, NOT validated on the PCB.
#include <Arduino.h>
#include <WiFi.h>
#include <WebServer.h>
#include "driver/pulse_cnt.h"
#include "esp_timer.h"
// Keep false until schematic, pin mapping, gate polarity and 4-bit counter are confirmed.
constexpr bool HARDWARE_VERIFIED = false;
constexpr int GATE_ACTIVE = HIGH; // MUST confirm U1 before changing HARDWARE_VERIFIED.
constexpr int GATE_PIN=26, CLEAR_PIN=27, PCNT_PIN=25;
constexpr int Q[4]={34,35,32,33};
constexpr uint32_t GATE_US=100000; // 100 ms, prototype only
const char* AP_NAME="RF-Meter-Lab";
const char* AP_PASS="RFmeter1234"; // Change before deploying; local lab only.
WebServer server(80);
pcnt_unit_handle_t unit=nullptr;
pcnt_channel_handle_t channel=nullptr;
long long seq=0, countDiv=0, actualUs=0;
int rem=0;
bool hasFrame=false;
void check(esp_err_t err){ if(err!=ESP_OK){Serial.println(esp_err_to_name(err)); while(true)delay(1000);} }
void setupCounter(){
  pinMode(GATE_PIN,OUTPUT); digitalWrite(GATE_PIN,!GATE_ACTIVE);
  pinMode(CLEAR_PIN,OUTPUT); digitalWrite(CLEAR_PIN,HIGH);
  for(int q:Q)pinMode(q,INPUT);
  pcnt_unit_config_t uc={}; uc.low_limit=-30000;uc.high_limit=30000;uc.flags.accum_count=1;
  check(pcnt_new_unit(&uc,&unit));
  pcnt_chan_config_t cc={};cc.edge_gpio_num=PCNT_PIN;cc.level_gpio_num=-1;
  check(pcnt_new_channel(unit,&cc,&channel));
  check(pcnt_channel_set_edge_action(channel,PCNT_CHANNEL_EDGE_ACTION_INCREASE,PCNT_CHANNEL_EDGE_ACTION_HOLD));
  check(pcnt_unit_add_watch_point(unit,30000));check(pcnt_unit_add_watch_point(unit,-30000));
  check(pcnt_unit_enable(unit));check(pcnt_unit_clear_count(unit));
}
void measureHardware(){
  digitalWrite(GATE_PIN,!GATE_ACTIVE);
  digitalWrite(CLEAR_PIN,LOW);delayMicroseconds(10);digitalWrite(CLEAR_PIN,HIGH);delayMicroseconds(10);
  check(pcnt_unit_clear_count(unit));check(pcnt_unit_start(unit));
  // Assumption: U1 allows one input clock per edge, Q0-Q3 binary ripple up,
  // PCNT_IN is /Q3, positive edge once every 16 input clocks.
  int64_t t0=esp_timer_get_time();digitalWrite(GATE_PIN,GATE_ACTIVE);
  while(esp_timer_get_time()-t0<GATE_US)delayMicroseconds(20);
  digitalWrite(GATE_PIN,!GATE_ACTIVE);int64_t t1=esp_timer_get_time();
  delayMicroseconds(10);check(pcnt_unit_stop(unit));
  int c=0;check(pcnt_unit_get_count(unit,&c));
  int r=0;for(int i=0;i<4;i++)r|=(digitalRead(Q[i])?1:0)<<i;
  countDiv=c;rem=r;actualUs=t1-t0;hasFrame=c>=0&&actualUs>0;++seq;
}
void measureDemo(){
  long n=100000+random(-150,151);countDiv=n/16;rem=n%16;actualUs=100000;hasFrame=true;++seq;
}
String payload(){
  char b[220];snprintf(b,sizeof(b),"{\"sequence\":%lld,\"gate_us\":%lld,\"pcnt\":%lld,\"remainder\":%d,\"divider\":16,\"source\":\"%s\"}",seq,actualUs,countDiv,rem,HARDWARE_VERIFIED?"hardware":"demo");return String(b);
}
void setup(){
  Serial.begin(115200);
  if(HARDWARE_VERIFIED)setupCounter();
  WiFi.mode(WIFI_AP);WiFi.softAP(AP_NAME,AP_PASS);
  Serial.println(WiFi.softAPIP());
  server.on("/api/measurement",HTTP_GET,[]{if(hasFrame)server.send(200,"application/json",payload());else server.send(503,"text/plain","No valid frame yet");});
  server.begin();
}
void loop(){
  server.handleClient();static unsigned long last=0;
  if(!hasFrame||millis()-last>=1000){last=millis();if(HARDWARE_VERIFIED)measureHardware();else measureDemo();if(hasFrame)Serial.println(payload());}
  delay(2);
}
