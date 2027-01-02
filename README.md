# TripPlanner

Aplicație web colaborativă pentru planificarea călătoriilor în grup, dezvoltată cu **ASP.NET Core MVC 10**, **Entity Framework Core 10**, **ASP.NET Core Identity**, **SQL Server LocalDB** și **Bootstrap 5**.

Permite organizarea călătoriilor, gestionarea participanților, planificarea și atribuirea activităților cu termene și statusuri, încărcarea de conținut media (imagini, videoclipuri locale și embed YouTube/Vimeo), colaborarea prin comentarii și control granular al accesului pe roluri.

---

## 1. Cerințe preliminare

* [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
* SQL Server LocalDB (inclus cu Visual Studio 2022/2026) sau o instanță SQL Server compatibilă
* (Opțional) EF Core CLI: `dotnet tool install --global dotnet-ef`

---

## 2. Configurare, migrări și pornire

### 2.1. Clonare și configurare bază de date

```powershell
git clone https://github.com/alexg6776/TripPlanner.git
cd TripPlanner/TripPlanner
```

Șirul de conectare implicit din `TripPlanner/appsettings.json` utilizează SQL Server LocalDB:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=aspnet-TripPlanner-4eacc725-8dbd-467f-aa48-f4a034d96d31;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

### 2.2. (Opțional) Configurare cheie API pentru serviciul de rezumat AI

Cheia nu este salvată în repository. Pentru testarea integrării AI (`AiSummary`), setează cheia prin **User Secrets** (din folderul `TripPlanner/TripPlanner`):

```powershell
dotnet user-secrets set "AiSummary:ApiKey" "CHEIA_TA_API"
```

### 2.3. Aplicarea migrărilor EF Core

Rulează comanda din folderul proiectului (`TripPlanner/TripPlanner`):

```powershell
dotnet ef database update
```

*(Sau din Visual Studio → **Package Manager Console**: `Update-Database`.)*

Migrările incluse în `TripPlanner/Data/Migrations/`:
1. `00000000000000_CreateIdentitySchema` — tabelele ASP.NET Core Identity
2. `20261205101456_AddDomainModels` — `Trips`, `TripParticipants`, `Activities`, `MediaItems`
3. `20261206120645_AddCommentAndAiTripSummary` — `Comments`, `AiTripSummaries`
4. `20261227102335_AddPerformanceIndexes` — indexuri compuse și de ordonare pentru interogări frecvente

### 2.4. Pornirea aplicației

```powershell
dotnet run
```

La pornire, `DbInitializer.SeedAsync` creează automat rolurile (`Admin`, `Member`) și populează baza de date cu date inițiale (dacă este goală).

URL-uri locale din `TripPlanner/Properties/launchSettings.json`:
* `https://localhost:7140`
* `http://localhost:5015`

---

## 3. Conturi de test preîncărcate

| Rol | Email | Parolă | Observații |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin@tripplanner.ro` | `Admin123!` | Vede toate călătoriile și le poate administra |
| **Organizator (Roma)** | `andrei@tripplanner.ro` | `Member123!` | Organizează *City break la Roma*; participă în *Bucegi* și *Maramureș* |
| **Organizator (Bucegi)** | `maria@tripplanner.ro` | `Member123!` | Organizează *Excursie în Munții Bucegi*; participă în *Roma* și *Maramureș* |
| **Organizator (Maramureș)** | `elena@tripplanner.ro` | `Member123!` | Organizează *Tabără foto în Maramureș*; participă în *Roma* (neimplicată în *Bucegi*) |

*Orice cont nou creat prin `/Identity/Account/Register` primește automat rolul `Member` și este autentificat imediat.*

---

## 4. Scenariu de demo (prezentare pas cu pas)

### Pasul 1 — Vizitator și înregistrare
1. Deschide pagina principală (`/`) ca utilizator neautentificat (prezentare platformă, avantaje, exemple).
2. Accesează `/Trips` sau `/Dashboard` → aplicația redirecționează automat la `/Identity/Account/Login`.
3. Opțional: creează un cont nou în `/Identity/Account/Register` (validare client + server în română, inclusiv reguli de parolă Identity) și verifică apariția `Hello <email>!` în navbar.

### Pasul 2 — Flux complet Organizator (`andrei@tripplanner.ro` / `Member123!`)
1. Autentifică-te ca **Andrei** și deschide **Dashboard** (`/Dashboard`) pentru a vedea călătoriile viitoare și filtrele pe activități/termene.
2. Intră în **Călătoriile mele** (`/Trips`, listă paginată) și creează o călătorie nouă (`/Trips/Create`) testând și validarea de date (`EndDate < StartDate` blochează submit-ul în browser și pe server).
3. Deschide *City break la Roma* (`/Trips/Details/{id}`):
   * Verifică badge-ul `Organizator` și butoanele `Editează` / `Șterge`.
   * Adaugă/elimină un participant din panoul **Participanți** (`/Trips/AddParticipant/{id}`).
   * Adaugă o activitate nouă (`/Activities/Create?tripId={id}`), editeaz-o și atribuie un responsabil din călătorie.

### Pasul 3 — Galerie media, YouTube/Vimeo și curățare fișiere
1. Din *City break la Roma*, deschide detaliile unei activități (`/Activities/Details/{id}`).
2. În tab-urile de media:
   * Încarcă o imagine validă (`.jpg`, `.png`, `.gif`, `.webp`, max `5 MB`) și verifică afișarea imediată în galerie.
   * Încarcă un fișier invalid (ex. `.txt` sau imagine > 5 MB) pentru a demonstra mesajele clare de eroare în română.
   * Adaugă un link YouTube sau Vimeo în tab-ul **YouTube / Vimeo** și verifică afișarea prin `iframe`.
3. Șterge un element media prin butonul **Șterge** (`DeleteMedia`) și observă eliminarea imediată din galerie și de pe disc (`TripPlanner/wwwroot/uploads/`).

### Pasul 4 — Participant, activități proprii, comentarii și autorizare `403`
1. Autentifică-te ca **Elena** (`elena@tripplanner.ro` / `Member123!`).
2. Intră în **Activitățile mele** (`/Activities/MyActivities`) și filtrează activitățile după status; actualizează statusul unei activități atribuite (`UpdateStatus`).
3. Deschide *City break la Roma* (`/Trips/Details/1`):
   * Verifică badge-ul `Participant` și lipsa butoanelor de editare/ștergere călătorie/activități/media.
   * Adaugă, editează și șterge un comentariu propriu pe o activitate.
4. Accesează direct în URL o acțiune neautorizată (ex. `/Trips/Edit/1` ca participant sau `/Trips/Details/2` pentru *Excursie în Munții Bucegi*, unde Elena nu este membră) → aplicația răspunde cu pagina dedicată **403 Acces interzis** (`/Home/AccessDenied`).

### Pasul 5 — Rol global `Admin` (`admin@tripplanner.ro` / `Admin123!`)
1. Autentifică-te ca **Admin**.
2. Deschide **Toate călătoriile** (`/Trips`) → sunt vizibile toate călătoriile din platformă (nu doar cele proprii).
3. Deschide orice călătorie → apare badge-ul `Admin` și sunt disponibile acțiunile de administrare pentru călătorie, activități, participanți și conținut media.

---

## 5. Documentație tehnică și diagrame

* [Arhitectura aplicației, roluri, fluxuri și diagrame E-R / Conceptuală (Markdown)](TripPlanner/docs/T23_Arhitectura_si_ERD.md)
* [Arhitectura aplicației și diagramele E-R / Conceptuală (PDF)](TripPlanner/docs/T23_Arhitectura_si_ERD.pdf)
* [Matrice rol × acțiune și checklist testare permisiuni (T18)](TripPlanner/docs/T18_Testare_Roluri_Permisiuni.md)
* Diagrame sursă în [`TripPlanner/docs/diagrams/`](TripPlanner/docs/diagrams/)
