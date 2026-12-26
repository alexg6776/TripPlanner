# T18 – Testare roluri și permisiuni (Matrice, Checklist și Buguri)

## 1. Conturi și date de test utilizate
* **Admin:** `admin@tripplanner.ro` / `Admin123!` (rol global `Admin`)
* **Organizator (Roma):** `andrei@tripplanner.ro` / `Member123!` (organizator pentru *City break la Roma*)
* **Participant (Roma):** `elena@tripplanner.ro` / `Member123!` (participantă la *City break la Roma*, neimplicată în *Excursie în Munții Bucegi*)
* **Member neimplicat (Bucegi):** `elena@tripplanner.ro` / `Member123!` (nu este nici organizator, nici participant în *Excursie în Munții Bucegi*)
* **Vizitator:** sesiune neautentificată

---

## 2. Matrice Rol × Acțiune

| Acțiune / Resursă | Vizitator | Member neimplicat | Participant | Organizator | Admin |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `Home/Index`, `Home/Privacy`, `Home/AccessDenied` | `200 OK` | `200 OK` | `200 OK` | `200 OK` | `200 OK` |
| `Dashboard/Index` | `302 → Login` | `200 OK` | `200 OK` | `200 OK` | `200 OK` |
| `Trips/Index` (listare călătorii) | `302 → Login` | Doar călătoriile proprii (exclude altele) | Doar călătoriile proprii | Doar călătoriile proprii | **Toate** călătoriile |
| `Trips/Create` (GET/POST) | `302 → Login` | `200 OK` / Creează (devine Organizator) | `200 OK` / Creează | `200 OK` / Creează | `200 OK` / Creează |
| `Trips/Details/{id}` | `302 → Login` | **`403 Forbidden`** | `200 OK` (badge `Participant`) | `200 OK` (badge `Organizator`) | `200 OK` (badge `Admin`) |
| `Trips/Edit/{id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Salvează | `200 OK` / Salvează |
| `Trips/Delete/{id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Șterge | `200 OK` / Șterge |
| `Trips/AddParticipant/{id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Adaugă | `200 OK` / Adaugă |
| `Trips/RemoveParticipant/{id}` (POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | Permis (blochează eliminarea organizatorului) | Permis (blochează eliminarea organizatorului) |
| `Activities/MyActivities` | `302 → Login` | Doar activitățile atribuite lui | Doar activitățile atribuite lui | Doar activitățile atribuite lui | Doar activitățile atribuite lui |
| `Activities/Details/{id}` | `302 → Login` | **`403 Forbidden`** | `200 OK` (doar vizualizare media & comentarii) | `200 OK` (+ upload media & Edit/Delete) | `200 OK` (+ upload media & Edit/Delete) |
| `Activities/Create?tripId={id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Creează | `200 OK` / Creează |
| `Activities/Edit/{id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Salvează | `200 OK` / Salvează |
| `Activities/Delete/{id}` (GET/POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | `200 OK` / Șterge | `200 OK` / Șterge |
| `Activities/Assign` (POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | Permis (doar membri ai călătoriei) | Permis (doar membri ai călătoriei) |
| `Activities/UploadImage/{id}` (POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | Permis | Permis |
| `Activities/UploadVideo/{id}` (POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | Permis | Permis |
| `Activities/AddVideoEmbed/{id}` (POST) | `302 → Login` | **`403 Forbidden`** | **`403 Forbidden`** | Permis | Permis |
| `Comments/Create` (POST) | `302 → Login` | **`403 Forbidden`** | Permis (formular vizibil) | Permis (formular vizibil) | `403` dacă nu e participant; permis dacă este |

---

## 3. Checklist de testare (verificat end-to-end HTTP – `63/63 PASS`)

- [x] **Neautentificat (`Vizitator`)**: `GET /` este public (`200`), iar rutele protejate (`/Dashboard`, `/Trips`, `/Trips/Details/{id}`, `/Trips/Create`, `/Activities/MyActivities`, `/Activities/Details/{id}`) redirecționează la `/Identity/Account/Login`.
- [x] **Member neimplicat (`elena@tripplanner.ro` pe Bucegi)**:
  - [x] `/Trips` nu afișează călătoriile la care nu participă și pe care nu le organizează.
  - [x] Accesul direct la `Trips/Details`, `Trips/Edit`, `Trips/Delete`, `Trips/AddParticipant`, `Activities/Create`, `Activities/Details`, `Activities/Edit`, `Activities/Delete`, `POST Activities/Assign`, `UploadImage`, `UploadVideo`, `AddVideoEmbed` și `Comments/Create` returnează `403 Forbidden` (`/Home/AccessDenied`).
- [x] **Participant (`elena@tripplanner.ro` pe Roma)**:
  - [x] Vede `Trips/Details` cu badge `Participant`, fără butoanele `Editează` / `Șterge` / `+ Adaugă activitate` / `+ Adaugă` / `Elimină` / `Atribuie participant`, dar cu formularul de comentarii.
  - [x] Vede `Activities/Details` doar în modul vizualizare (fără tab-urile de upload imagine/video/embed și fără `Editează` / `Șterge`).
  - [x] Orice cerere directă (`GET` sau `POST`, inclusiv cu `Id` falsificat în body pe `POST Edit`) către acțiunile de management returnează `403 Forbidden`.
  - [x] `POST Comments/Create` trece de autorizare (ajunge în validarea de conținut).
- [x] **Organizator (`andrei@tripplanner.ro` pe Roma)**:
  - [x] Vede badge `Organizator`, toate acțiunile de administrare a călătoriei/activităților/participanților/media (`200 OK`) și formularul de comentarii.
- [x] **Admin (`admin@tripplanner.ro`)**:
  - [x] Vede toate călătoriile în `/Trips` (`Toate călătoriile`).
  - [x] Vede badge `Admin` în `Trips/Details` și are acces deplin la editare/ștergere călătorii, activități, participanți și upload/embed media (`200 OK`).
  - [x] Dacă nu este participant sau organizator în călătorie, formularul de comentarii este ascuns în UI și `POST Comments/Create` returnează `403 Forbidden` (conform politicii Sprint 2 pentru comentarii).

---

## 4. Buguri identificate în T18 (pentru coloana `BUGS` în Trello)

### `BUG 2` – `POST Edit` cu câmpul `Id` modificat în body ocolea verificarea de autorizare (returna `404` în loc de `403`)
* **Severitate:** Medie (Autorizare / Route Binding)
* **Pași de reproducere:**
  1. Autentificare ca **Participant** (ex. `elena@tripplanner.ro`) pe călătoria #1 (`City break la Roma`).
  2. Trimitere `POST /Trips/Edit/1` sau `POST /Activities/Edit/1` cu valoarea `Id=99999` în corpul formularului.
* **Comportament inițial (bug):** ASP.NET Core MVC prioritizează `FormValueProvider` înaintea `RouteValueProvider`, astfel încât parametrul `int id` prelua valoarea `99999` din formular în loc de `1` din rută și returna `404 Not Found` înainte să ruleze verificarea `403` pe resursa `1`.
* **Rezolvare aplicată:** Adăugat `[FromRoute]` pe parametrul `id` în `TripsController.Edit([FromRoute] int id, ...)` și `ActivitiesController.Edit([FromRoute] int id, ...)`.
* **Verificare după fix:** Re-testat prin scriptul live pe aplicație — ambele cereri returnează acum `403` (`/Home/AccessDenied`).
