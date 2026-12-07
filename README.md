# Sheru Bhai: Arban Tarban

Boli (auction) + idle tycoon game. Unity 6000.0.83f1, Android, Acrota.

- Saara game `Assets/SheruBhai/Runtime/Game.cs` se runtime pe banta hai. Scene khaali hai.
- Cloud build: `.github/workflows/android.yml` (main pe push ya manual run). Har build se pehle Harish se poochna hai.
- Repo secrets chahiye: UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD.
- Economy pacing: `python3 Tools/sim_economy.py`.
