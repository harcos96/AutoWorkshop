# AutoWorkshop – Autószerelő munkanyilvántartó (.NET 10)

Modern, rétegezett **.NET 10** alapú webalkalmazás autószerelő műhelyek számára, ügyfelek és javítási munkák nyilvántartására, egyirányú munkafolyamat-követéssel és dinamikus munkaóra-becsléssel.

---

## Gyors indítás (1 kattintás / 1 parancs)

A projekt gyökerében két gyorsindító fájl található:
- **Dupla kattintás Windowsban:** `start.cmd`
- **PowerShellből (`AutoWorkshop` mappában):**
  ```powershell
  .\start.ps1
  ```

A gyorsindító automatikusan:
1. Beállítja a `.NET 10 SDK` elérési útját (`%USERPROFILE%\.dotnet`, ha ott van telepítve).
2. Lefordítja a teljes `AutoWorkshop.slnx` solutiont.
3. Elindítja az **API-t** (`http://localhost:5150`) és a **Blazor WebAssembly** felületet (`http://localhost:5250`).
4. Kilépéskor (`Enter` vagy `Ctrl+C`) mindkét szervert tisztán leállítja.

### Elérési címek futtatás közben
| Szolgáltatás | Cím |
|---|---|
| **Webes felület (Blazor WASM)** | http://localhost:5250 |
| **REST Web API** | http://localhost:5150 |
| **Swagger UI (API tesztelés)** | http://localhost:5150/swagger |
| **OpenAPI JSON séma** | http://localhost:5150/openapi/v1.json |

---

## Kézi indítás (PowerShell)

Ha a gépeden a `.NET 10 SDK` a felhasználói mappában (`%USERPROFILE%\.dotnet`) van telepítve, minden új PowerShell ablakban futtasd először ezt a sort:

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:DOTNET_ROOT;$env:PATH"
```

### Fordítás és tesztek futtatása
```powershell
dotnet build AutoWorkshop.slnx
dotnet test AutoWorkshop.slnx --no-build
```

### Szerverek indítása külön terminálokban
1. **Backend (API):**
   ```powershell
   dotnet run --project AutoWorkshop.Api --launch-profile http
   ```
2. **Frontend (Blazor WASM):**
   ```powershell
   dotnet run --project AutoWorkshop.Web --launch-profile http
   ```

---

## API kulcsok, titkosítás és konfigurációs kulcsok

> **Külső API kulcs nem szükséges!** Az alkalmazás 100%-ban lokálisan fut (beépített SQLite adatbázissal), nem igényel külső fizetős vagy regisztrációhoz kötött API kulcsot.

### Főbb konfigurációs kulcsok

| Projekt / Fájl | Konfigurációs kulcs | Alapértelmezett érték | Szerep |
|---|---|---|---|
| `AutoWorkshop.Api/appsettings.json` | `ConnectionStrings:WorkshopDb` | `Data Source=autoworkshop.db` | SQLite adatbázisfájl elérési útja (induláskor automatikusan migrált) |
| `AutoWorkshop.Api/appsettings.json` | `Cors:AllowedOrigins` | `http://localhost:5250`, `https://localhost:7250` | Engedélyezett frontend origin címek |
| `AutoWorkshop.Api/appsettings.json` | `Serilog:WriteTo` | Konzol + `logs/autoworkshop-.log` (10 MB / nap, 7 fájl) | Strukturált naplózás |
| `AutoWorkshop.Web/wwwroot/appsettings.json` | `ApiBaseUrl` | `http://localhost:5150/` | A backend API alap URL-je |

---

## REST API végpontok

Az API JSON formátumban kommunikál (`JsonStringEnumConverter` segítségével az enumok szövegként jelennek meg), minden hibát RFC 7807 magyar `ProblemDetails` / `ValidationProblemDetails` formátumban ad vissza.

### Ügyfelek (`/api/customers`)
| Metódus | Útvonal | Leírás | Válaszok |
|---|---|---|---|
| `GET` | `/api/customers` | Összes ügyfél listázása | `200 OK` |
| `GET` | `/api/customers/{id}` | Egy ügyfél lekérése ID alapján | `200 OK`, `404` |
| `GET` | `/api/customers/{id}/repair-jobs` | Egy ügyfélhez tartozó összes munka | `200 OK`, `404` |
| `POST` | `/api/customers` | Új ügyfél létrehozása | `201 Created`, `400` |
| `PUT` | `/api/customers/{id}` | Ügyfél adatainak frissítése | `200 OK`, `400`, `404` |
| `DELETE` | `/api/customers/{id}` | Ügyfél törlése (kaszkádolva törli a munkáit is) | `204 No Content`, `404` |

### Javítási munkák (`/api/repair-jobs`)
| Metódus | Útvonal | Leírás | Válaszok |
|---|---|---|---|
| `GET` | `/api/repair-jobs` | Összes munka listázása dinamikus munkaóra-becsléssel | `200 OK` |
| `GET` | `/api/repair-jobs/{id}` | Egy munka lekérése ID alapján | `200 OK`, `404` |
| `POST` | `/api/repair-jobs` | Új munka felvétele (`Felvett Munka` állapotban indul) | `201 Created`, `400`, `404` |
| `PUT` | `/api/repair-jobs/{id}` | Munka teljes szerkesztése + előrehaladó állapotváltás | `200 OK`, `400`, `404` |
| `PATCH` | `/api/repair-jobs/{id}/status` | Állapot előreléptetése és opcionális javítási napló | `200 OK`, `400`, `404` |
| `DELETE` | `/api/repair-jobs/{id}` | Munka törlése | `204 No Content`, `404` |

---

## Projektstruktúra (`AutoWorkshop.slnx`)

- **`AutoWorkshop.Api`** – ASP.NET Core Web API (.NET 10, EF Core SQLite, Serilog, OpenAPI/Swagger, központi `WorkshopExceptionHandler`).
- **`AutoWorkshop.Web`** – Blazor Standalone WebAssembly alkalmazás magyar felülettel (`hu-HU` kultúra), kliens + szerver validációval.
- **`AutoWorkshop.Contracts`** – Megosztott DTO-k, enumok és validációs szabályok (`NotWhiteSpace`, `ValidEmail`, `LicensePlate`, `ManufactureYear`).
- **`AutoWorkshop.Tests`** – **293 db** automatizált teszt (`xUnit` + `NSubstitute` + in-memory SQLite).

---

## Főbb üzleti szabályok

- **Rendszámformátum:** Régi (`XXX-YYY`, pl. `ABC-123`) és 2022-től bevezetett új magyar (`XX XX-YYY`, pl. `AA BB-123`) nagybetűs formátum támogatott.
- **Egyirányú állapotváltás:** `Felvett Munka` → `Elvégzés alatt` → `Befejezett`. Visszalépés tiltott (`400 Bad Request`).
- **Javítási napló:** `Befejezett` állapotnál kötelező (nem lehet üres vagy csupa szóköz).
- **Dinamikus munkaóra-becslés:**
  `Becsült óra = kategória alapóra × járműkor súly × hiba súlyosság × aktív műhely-leterheltség` (2 tizedesjegyre kerekítve).
  - Kategóriák: `Karosszéria (3)`, `Motor (8)`, `Futómű (6)`, `Fékberendezés (4)`
  - Járműkor: `<5 év: 0,5`, `5–9 év: 1,0`, `10–19 év: 1,5`, `≥20 év: 2,0`
  - Súlyosság: `1–2: 0,2`, `3–4: 0,4`, `5–7: 0,6`, `8–9: 0,8`, `10: 1,0`
  - Aktív (nem befejezett) munkák száma: `<2: 1,0`, `2–4: 1,2`, `5–6: 1,4`, `≥7: 2,0`
