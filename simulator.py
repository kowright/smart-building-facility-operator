import json
import math
import random
import time
import paho.mqtt.client as mqtt

BROKER_HOST = "127.0.0.1"
BROKER_PORT = 1883
TELEMETRY_TOPIC = "building/telemetry"
PUBLISH_INTERVAL_SEC = 1.0

# Pause conveyor_1 every 25s for 14s so Unity's staleAfterSeconds (e.g. 5s) triggers
STALE_ASSET_ID = "conveyor_1"
STALE_CYCLE_SEC = 25.0
STALE_PAUSE_SEC = 14.0

ASSETS = [
    {
        "assetId": "conveyor_1",
        "metricName": "Speed",
        "unit": "m/s",
        "base": 5.0,
        "swing": 5.0,
        "phase": 1.4,
    },
    {
        # For Unity Smart Operator Room
        "assetId": "room_1",
        "metricName": "Temperature",
        "unit": "F",
        "base": 32.0,
        "swing": 15.0,
        "phase": 1.4,
    },
    #    {
    #    # For Three.js Bedroom 
    #    "assetId": "room_1",
    #    "metricName": "Temperature",
    #    "unit": "F",
    #    "base": 75.0,
    #    "swing": 20.0,
    #    "phase": 1.4,
    #},
    {
        "assetId": "piping_1",
        "metricName": "Gallons Per Minute",
        "unit": "gpm",
        "base": 35.0,
        "swing": 20.0,
        "phase": 2.6,
    },
]


def on_connect(client, userdata, flags, reason_code, properties=None):
    print(f"[MQTT] Connected to {BROKER_HOST}:{BROKER_PORT} (rc={reason_code})")


def is_stale_window(now: float, start_time: float) -> bool:
    elapsed = (now - start_time) % STALE_CYCLE_SEC
    return elapsed >= (STALE_CYCLE_SEC - STALE_PAUSE_SEC)


def main():
    client = mqtt.Client(
        callback_api_version=mqtt.CallbackAPIVersion.VERSION2,
        client_id="smart-building-sim-01",
    )
    client.on_connect = on_connect
    client.connect(BROKER_HOST, BROKER_PORT, keepalive=60)
    client.loop_start()

    start_time = time.monotonic()

    try:
        while True:
            now = time.monotonic()
            t = now - start_time

            for idx, asset in enumerate(ASSETS):
                asset_id = asset["assetId"]

                if asset_id == STALE_ASSET_ID and is_stale_window(now, start_time):
                    continue

                wave = math.sin(t * 0.25 + asset["phase"])
                noise = random.uniform(-0.35, 0.35)
                value = round(max(0.0, asset["base"] + wave * asset["swing"] + noise), 2)

                payload = {
                    "assetId": asset_id,
                    "value": value,
                    "metricName": asset["metricName"],
                    "unit": asset["unit"],
                }

                client.publish(TELEMETRY_TOPIC, json.dumps(payload), qos=1)
                print(f"[TX] {TELEMETRY_TOPIC} -> {payload}")

            time.sleep(PUBLISH_INTERVAL_SEC)
    except KeyboardInterrupt:
        print("\n[SIM] Stopping simulator...")
    finally:
        client.loop_stop()
        client.disconnect()


if __name__ == "__main__":
    main()