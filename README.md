<img width="1908" height="873" alt="operator1" src="https://github.com/user-attachments/assets/ea2333fd-e791-48d9-b10f-f8f085920986" />

## DESCRIPTION

Smart building prototype with a python file simulating different data streams of different types of telemetry you may find in a factory setting. 

## KEY FEATURES 

### UX:

#### Hierarchy panel:
It lists every asset, you can click every asset to be zoomed to it, it displays the status of the asset configured to that machinery's needs and a connected status to the broker sending over the telemetry data.

#### Detailed asset panel:
Shows the asset's name, it's live value and unit of measurement, a graph of what the history of the incoming values, information about what unit of measurement and thresholds that the asset's status corresponds to the status of the asset according to the above measurements & thresholds and a feed time of when the last measurement came through to detect disconnection or staleness of the data feed.

#### Visual view:
Models of each asset that can be clicked in the view and the green arrow shows selection and it is zoomed on. Also upon clicking the asset (either in the view or in the hierarchy panel), the asset's detailed panel comes up. While the live feed of data comes through, the asset will change color from it's original color to yellow (warning) then to critical (red).

### SYSTEM ARCHITECTURE: 

Python script (`simulator.py`) produces sample telemetry payload JSON data that is sent to Mosquitto locally. Mosquitto is subscribed to by Unity using a MQTT package so the data from the script reaches Unity.

`MQTTClientSubscriber` parses incoming JSON telemetry, validates payload types and target asset/zone IDs, then 

`EventHub` sends a event when telemetry comes through from the MQTT client.

`BuildingAssetTelemetry` takes the event and makes a record of it while it also evaluates comfort operating thresholds (such as normal, warning/cold, or critical states), and tracks last-seen timestamps to flag stale telemetry when updates stop past a timeout window. It adds the record to its records and sends another event with the telemetry data to 

`AssetTelemetryStatusVisuals` which controls every assets visuals. The individual assets which are controlled by 

`SelectableBuildingAsset` get notified so the model visual representation of the asset can change its specific model the way it needs to be. 



## SETUP

1. Clone repo
2. Run python file from root of project (this file and mosquitto file are based off local development and default ports- change broker URL & port as needed)
```

python simulator.py 

```
3. Run Mosquitto with a local file with this in it:
   
```
listener 1883 
allow_anonymous true

listener 9001
protocol websockets
allow_anonymous true

```
4. Open Unity project or run build in `./Builds/SmartBuildingFacilityOperator.exe`

Other gifs:

Piping asset:

<img width="1266" height="606" alt="operator2piping" src="https://github.com/user-attachments/assets/5efcb22e-e0fd-4d9f-b95c-dad488c6b0b9" />

Conveyor asset: 

<img width="1266" height="606" alt="operator2conveyor" src="https://github.com/user-attachments/assets/f6ee4011-cd45-40ef-b0ba-5f11a11e1801" />

Room asset: 

<img width="1266" height="606" alt="operator2room" src="https://github.com/user-attachments/assets/2aa3e49a-d415-4338-9e58-e21eef29c692" />

