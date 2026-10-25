# LazioMover • Infomobilità Intelligente Cotral & TPL Regione Lazio

Web Application Mobile-First per i pendolari della Regione Lazio (Asse Prenestino, Castelli Romani, Valle dell'Aniene, Valle del Sacco e Hub di Roma), sviluppata in **.NET 10**, **SQLite (`laziomover.db`)** in modalità WAL ad alte prestazioni, pronta per il deploy su **Windows Server IIS**.

---

## Funzionalità Principali

1. **Ricerca Tratte Dirette + Coincidenze Intelligenti (TPL + Cotral):**
   - Ricerca istantanea tra i 24 principali snodi (Zagarolo Stazione FS, Zagarolo Centro Storico, Palestrina, Roma Anagnina, Roma Ponte Mammolo, Pantano Metro C, Frascati, Grottaferrata, Albano, Velletri, Subiaco, Tivoli, Valmontone, Colleferro).
   - Calcolo automatico sia delle **corse dirette** sia delle **soluzioni integrate con 1 cambio** (es. *Navetta TPL Zagarolo Centro → Stazione FS + Cotral per Roma Anagnina*).
   - Telemetria in tempo reale simulata (banchina di partenza, modello autobus e matricola sociale, stato puntualità, affollamento stimato, tariffa Metrebus e compatibilità **Tap&Go Contactless**).
2. **Bus nelle Vicinanze (GPS HTML5 + Formula di Haversine + Mappa Leaflet):**
   - Calcolo spaziale in metri tramite coordinate geografiche SQLite (`GET /api/stops/nearby`) con stima dei minuti a piedi e prossime partenze per ogni fermata.
   - Include preset rapidi per testare la geolocalizzazione sui principali comuni del Lazio anche da postazione desktop.
3. **Palina Elettronica LED in Tempo Reale (`GET /api/stops/{id}/board`):**
   - Teleindicatore luminoso in stile stazione per qualsiasi fermata Cotral o TPL.
4. **Preferiti Casa-Lavoro con Countdown Live:**
   - Salvataggio rapido delle tratte abituali con conto alla rovescia alla prossima partenza e inversione rapida del viaggio di ritorno.
5. **Stato Rete, Hub Regionali e Avvisi Infomobilità:**
   - Monitoraggio live dei terminali (Anagnina, Ponte Mammolo, Zagarolo FS, Pantano Metro C) e bollettini su deviazioni, corse scolastiche e validatori Tap&Go.

---

## Avvio Rapido in Locale

```bash
dotnet run
```

Per generare il pacchetto di pubblicazione per **IIS (Windows Server)**:

```bash
dotnet publish -c Release -o ./publish
```

Su Windows Server è possibile eseguire direttamente lo script PowerShell [`deploy-iis.ps1`](./deploy-iis.ps1) per creare l'Application Pool (`No Managed Code`), configurare i permessi ACL `icacls` su `laziomover.db` per `IIS AppPool\LazioMoverPool` e avviare il sito.

