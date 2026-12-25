# NASA Data Usage

## Dataset
**NASA Space Weather Database Of Notifications, Knowledge, Information (DONKI)**, Solar Energetic Particle (SEP) records, run by the Community Coordinated Modeling Center (CCMC) at NASA Goddard.
- Database: https://kauai.ccmc.gsfc.nasa.gov/DONKI/
- API used: `https://api.nasa.gov/DONKI/SEP?startDate=…&endDate=…&api_key=DEMO_KEY`
- Retrieved: **2026-11-14**, six 60-day windows covering 2024-01-01 to 2024-12-25 (the API allows at most 60 days per request).
- Note: DONKI pages label their content as experimental research information. Official forecasts come from NOAA SWPC.

This data source is named in the official challenge text ("solar activity and radiation risk from the Space Weather Database (DONKI)").

## Processing (`Assets/MarsColony/Resources/Data/donki_sep_2024.json`)
1. 119 raw SEP records were downloaded.
2. Records were grouped by their earliest linked solar activity (flare/CME ID). One solar event is often detected by several instruments.
3. Records detected **only** by models (`MODEL: REleASE…`) were removed, leaving measured detections only.
4. Result: **27 events**. Each keeps the original `sepID`, date, instrument names, the linked activity ID and the DONKI link.
5. Gameplay severity tier (a classification we made up, documented in the JSON `note`):
   - **Severe**: detected by GOES >100 MeV (6 events)
   - **Strong**: detected by GOES >10 MeV (10 events)
   - **Moderate**: other detections only (SOHO, ACE, STEREO-A) (11 events)

No values were changed. IDs, dates and instrument names are copied exactly as returned.

## How the game uses it
- Each mission's `EventDirector` picks one real event (80% chance from Strong/Severe) using the run's seed.
- The tier sets the peak dose rate outside the habitat. The event title shows the tier, and the modal shows: *"This storm is modeled on a REAL solar particle event from NASA's DONKI space weather database: `<sepID>`, detected by `<instrument>` on `<date>`. (Detected near Earth; the strength on Mars is a game estimate.)"*
- The player's choice (shelter / water wall / keep working) together with the habitat shielding level decides the dose, and that dose feeds the objectives, the outcome and the debrief.

## Honesty and limitations
- **Archived, not live.** The UI labels it "REAL NASA DATA (archived, not live)". The game makes no network calls.
- **Detected near Earth or at STEREO-A, not at Mars.** Particle flux at Mars depends on where Mars sits relative to the event, and Mars' atmosphere blocks part of the dose. The Mars dose in the game is an amplified gameplay estimate.
- If the JSON is missing or unreadable, a single built-in fallback record (one of the same real events) is used and a warning is logged.

## Other NASA resources used (facts, not datasets)
Curiosity RAD measurements, MOXIE results, ISS water recovery, Opportunity's 2018 dust storm, NASA-STD-3001 radiation limits, Veggie and SWIM. Full citations are in [SCIENCE_SOURCES.md](SCIENCE_SOURCES.md).

## Space Agency partner resource
Canadian Space Agency (CSA) Mars page, for the Earth–Mars communication delay: https://www.asc-csa.gc.ca/eng/astronomy/solar-system/mars.asp
