# T23 – Diagramele E-R, Conceptuală și Arhitectura Aplicației TripPlanner

Acest document centralizează secțiunea de arhitectură și modelare a bazei de date pentru raportul final al proiectului **TripPlanner** (ASP.NET Core MVC 10, Entity Framework Core 10, ASP.NET Core Identity, SQL Server LocalDB).

---

## 1. Diagramele bazei de date

### 1.1. Diagrama Entitate-Relație (E-R)
![Diagrama E-R TripPlanner](diagrams/trip_planner_er.png)

### 1.2. Diagrama Conceptuală (tabele, chei primare și externe)
![Diagrama Conceptuală TripPlanner](diagrams/trip_planner_conceptual.png)

### 1.3. Structura tabelelor, relații și reguli de ștergere (`ApplicationDbContext`)

| Tabelă | Cheie Primară (PK) | Chei Externe (FK) și comportament la ștergere | Rol în aplicație |
| :--- | :--- | :--- | :--- |
| `AspNetUsers` (`IdentityUser`) | `Id` | — | Conturile utilizatorilor autentificați |
| `AspNetRoles` (`IdentityRole`) | `Id` | — | Rolurile globale: `Admin` și `Member` |
| `AspNetUserRoles` | `(UserId, RoleId)` | `UserId` → Users, `RoleId` → Roles | Asocierea utilizatorilor cu rolurile globale |
| `Trips` | `Id` | `OrganizerId` → Users (`Restrict`) | Călătoriile planificate (titlu, destinație, descriere, perioadă) |
| `TripParticipants` | `(TripId, UserId)` | `TripId` → Trips (`Cascade`), `UserId` → Users (`Restrict`) | Relația M:N dintre utilizatori și călătorii + `JoinedAt` |
| `Activities` | `Id` | `TripId` → Trips (`Cascade`), `AssignedUserId` → Users (`SetNull`) | Activitățile unei călătorii (`Todo`, `InProgress`, `Completed`) |
| `MediaItems` | `Id` | `ActivityId` → Activities (`Cascade`) | Imagini (`Image`), video local (`VideoUpload`) și embed (`VideoEmbed`) |
| `Comments` | `Id` | `ActivityId` → Activities (`Cascade`), `UserId` → Users (`Restrict`) | Comentariile membrilor pe activități (`CreatedAt`) |
| `AiTripSummaries` | `Id` | `TripId` → Trips (`Cascade`) | Rezumatele AI generate pentru o călătorie |

**Indexuri de performanță (migrarea `AddPerformanceIndexes`):**
* `IX_Trips_StartDate` pe `Trips(StartDate)` — ordonarea cronologică și paginarea în lista de călătorii (`Trips/Index`).
* `IX_Activities_TripId_StartDate` pe `Activities(TripId, StartDate)` — afișarea ordonată a activităților în pagina călătoriei.
* `IX_Activities_AssignedUserId_Status_EndDate` pe `Activities(AssignedUserId, Status, EndDate)` — filtrarea și sortarea în pagina personală `Activitățile mele`.
* `IX_Comments_ActivityId_CreatedAt` pe `Comments(ActivityId, CreatedAt)` — afișarea cronologică a comentariilor pe activitate.
* `IX_MediaItems_ActivityId_MediaType` pe `MediaItems(ActivityId, MediaType)` — separarea eficientă între imagini și videoclipuri.

---

## 2. Arhitectura pe straturi

Aplicația respectă arhitectura **MVC stratificată (Layered Architecture)** cu separare clară a responsabilităților și injectare de dependențe (`DI` în `Program.cs`):

1. **Stratul de Prezentare (`Views/`, `Areas/Identity/`, `wwwroot/`):**
   * Razor Views bazate pe **Bootstrap 5** cu layout dinamic (`_Layout.cshtml`, `_LoginPartial.cshtml`) adaptat stării de autentificare și rolului (`Admin` vs `Member` vs `Vizitator`).
   * Stiluri responsive în `wwwroot/css/site.css` pentru desktop și mobil.
   * Validare client-side prin **jQuery Validation + Unobtrusive** (`_ValidationScriptsPartial.cshtml` + `wwwroot/js/validation-ro.js`), aliniată 1:1 cu regulile de pe server (inclusiv intervale de date `dateafter`, extensii `fileext` și dimensiuni `filesize`).

2. **Stratul de Control și Validare (`Controllers/`, `ViewModels/`, `Validation/`):**
   * **Controllere MVC:**
     * `HomeController` — pagina de prezentare, confidențialitate și pagini dedicate de eroare (`AccessDenied` 403, `StatusCode` 404/413, `Error`).
     * `DashboardController` — panoul principal autentificat (`[Authorize]`).
     * `TripsController` — CRUD călătorii, listare paginată cu proiecție SQL (`Index`), detalii și gestionare participanți (`AddParticipant`, `RemoveParticipant`).
     * `ActivitiesController` — CRUD activități, pagina `MyActivities` cu filtre de status, atribuire responsabil (`Assign`), încărcare/embed și ștergere media (`UploadImage`, `UploadVideo`, `AddVideoEmbed`, `DeleteMedia`).
     * `CommentsController` — adăugarea comentariilor pe activități (`Create`).
   * **ViewModels (`ViewModels/`):** separă contractul formularelor și paginilor de entitățile EF Core (`TripFormViewModel`, `TripIndexViewModel`, `TripDetailsViewModel`, `AddParticipantViewModel`, `ActivityFormViewModel`, `ActivityDetailsViewModel`, `MyActivitiesViewModel`, `AddCommentViewModel`, `DashboardViewModel`).
   * **Validatori (`Validation/DateAfterAttribute.cs`):** implementează atât `ValidationAttribute` (server), cât și `IClientModelValidator` (client) pentru compararea datelor de început/sfârșit.

3. **Stratul de Securitate și Autorizare (`Authorization/` + Identity):**
   * Autentificare pe bază de cookie ASP.NET Core Identity, mesaje de eroare localizate în română (`RomanianIdentityErrorDescriber`) și rută dedicată pentru acces interzis (`/Home/AccessDenied` → HTTP `403`).
   * Politici bazate pe resurse (`IAuthorizationService`):
     * `AppPolicies.IsTripOrganizer` (`TripOrganizerRequirement` + `TripOrganizerAuthorizationHandler`) — permite administrarea călătoriei/activităților/media doar pentru `Admin` sau organizatorul călătoriei (`Trip.OrganizerId == userId`).
     * `AppPolicies.IsTripMember` (`TripMemberRequirement` + `TripMemberAuthorizationHandler`) — permite accesul la vizualizarea călătoriei și activităților doar pentru `Admin`, organizator sau participanții din `TripParticipants`.

4. **Stratul de Servicii (`Services/`):**
   * `IFileStorageService` / `LocalFileStorageService` — validare tip MIME, extensie și dimensiune (`5 MB` imagini, `25 MB` video), generare nume unic `Guid`, curățare automată a fișierelor parțiale la erori I/O și ștergere securizată de pe disc cu protecție împotriva path traversal (`wwwroot/uploads/`).
   * `VideoEmbedUrlParser` — validare și normalizare a linkurilor YouTube (`watch`, `youtu.be`, `shorts`, `live`, `embed`) și Vimeo către URL-uri sigure `iframe`.
   * Configurare tipizată prin `IOptions<T>`: `FileStorageOptions`, `AiSummaryOptions`.

5. **Stratul de Persistență (`Data/`, `Models/`):**
   * `ApplicationDbContext` extinde `IdentityDbContext`, folosește `QuerySplittingBehavior.SplitQuery`, `.AsNoTracking()` pe interogările de citire și indexuri compuse.
   * `DbInitializer` creează rolurile `Admin` / `Member` și populează datele de test (4 utilizatori, 3 călătorii, 6 activități și comentarii inițiale).

---

## 3. Roluri și permisiuni

| Rol | Nivel | Drepturi principale | Restricții (răspuns `403` / redirect) |
| :--- | :--- | :--- | :--- |
| **Vizitator** | Neautentificat | Vizualizare pagină de prezentare (`Home/Index`), `Privacy`, pagini Login/Register | Orice rută protejată redirecționează către `/Identity/Account/Login` |
| **Member (neimplicat)** | Autentificat | Creare călătorie proprie (devine `Organizator`), Dashboard, `Activitățile mele` | Nu vede călătoriile altora; acces direct pe călătorii/activități străine → `403` |
| **Participant** | Per călătorie (`TripParticipants`) | Vizualizare `Trips/Details` și `Activities/Details` (media + comentarii), postare comentarii | Nu poate edita/șterge călătoria sau activitățile, nu poate gestiona participanți/media → `403` |
| **Organizator** | Per călătorie (`Trip.OrganizerId`) | Control complet pe călătoria proprie: editare/ștergere călătorie, adăugare/eliminare participanți, CRUD activități, atribuire responsabili, upload/embed/ștergere media, comentarii | Nu poate modifica călătoriile altor organizatori → `403`; nu se poate elimina pe sine ca organizator |
| **Admin** | Global (`AppRoles.Admin`) | Vizualizare toate călătoriile platformei și acces de administrare pe orice călătorie, activitate, participant și conținut media | Formularul de comentarii este activ doar pe călătoriile în care este organizator sau participant |

---

## 4. Fluxurile principale ale aplicației

### Fluxul 1: Înregistrare și autentificare
1. Utilizatorul accesează `/Identity/Account/Register` sau `/Identity/Account/Login`.
2. La înregistrare, `RegisterModel` creează `IdentityUser`, îl asociază automat cu rolul `Member` și autentifică utilizatorul direct.
3. Navbar-ul dinamic (`_Layout.cshtml`, `_LoginPartial.cshtml`) adaptează meniul în funcție de autentificare și rol (`Dashboard`, `Călătoriile mele` / `Toate călătoriile`, `Activitățile mele`, `Creează călătorie`, dropdown `Administrare` pentru `Admin`).

### Fluxul 2: Creare călătorie și administrare participanți
1. În `Trips/Create`, utilizatorul completează datele (validate client + server prin `TripFormViewModel` și `DateAfterAttribute`).
2. `TripsController.Create` setează `OrganizerId = userId` și adaugă automat organizatorul în `TripParticipants`.
3. `Trips/Index` încarcă lista paginată (`PageSize = 6`) printr-o proiecție SQL `AsNoTracking()` cu `ParticipantsCount` și `ActivitiesCount`.
4. Organizatorul (sau `Admin`) caută utilizatori în `Trips/AddParticipant` și îi adaugă sau elimină (`RemoveParticipant`), caz în care activitățile atribuite participantului eliminat devin automat neatribuite (`AssignedUserId = null`).

### Fluxul 3: Planificare activități, atribuire și comentarii
1. Organizatorul creează/editează/șterge activități (`Activities/Create`, `Edit`, `Delete`) și atribuie responsabili dintre membrii călătoriei (`Activities/Assign`).
2. Participanții își urmăresc sarcinile în `Activities/MyActivities`, filtrate pe status (`De făcut`, `În desfășurare`, `Finalizate`) și cu indicatori vizuali pentru termene apropiate sau depășite.
3. Membrii călătoriei adaugă comentarii prin `Comments/Create`, afișate în ordine cronologică pe `Trips/Details` și `Activities/Details`.

### Fluxul 4: Gestionare media și curățare automată de pe disc
1. Organizatorul (sau `Admin`) încarcă imagini (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, max 5 MB), videoclipuri (`.mp4`, `.webm`, `.mov`, max 25 MB) sau adaugă linkuri YouTube/Vimeo în `Activities/Details`.
2. `LocalFileStorageService` validează tipul, extensia și dimensiunea, salvează fișierul în `wwwroot/uploads/` (servit la runtime prin `UseStaticFiles`) și creează înregistrarea `MediaItem`. Eșecurile întorc mesaje clare în română și curăță fișierele parțiale.
3. La ștergerea individuală (`Activities/DeleteMedia`), ștergerea activității (`Activities/Delete`) sau ștergerea călătoriei (`Trips/Delete`), înregistrările sunt șterse din SQL Server, iar fișierele locale asociate sunt șterse de pe disc prin `IFileStorageService.DeleteFile`.
