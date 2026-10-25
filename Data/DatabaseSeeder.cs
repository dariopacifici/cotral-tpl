using LazioMover.Models;
using Microsoft.EntityFrameworkCore;

namespace LazioMover.Data;

public static class DatabaseSeeder
{
    public static async Task EnsureSeededAsync(LazioMoverDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // Abilita WAL mode su SQLite per letture concorrenti ad alte prestazioni su IIS
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");

        if (await db.Stops.AnyAsync())
        {
            return;
        }

        var stops = new List<Stop>
        {
            new() { Id = 1, Name = "Roma Anagnina (Metro A - Terminal Cotral)", Type = "Cotral", Latitude = 41.8427, Longitude = 12.5861, Municipality = "Roma", Corridor = "Hub Roma Sud-Est", MetrebusZone = "A", DefaultPlatform = "Banchina 6", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 2, Name = "Roma Ponte Mammolo (Metro B - Terminal Cotral)", Type = "Cotral", Latitude = 41.9209, Longitude = 12.5653, Municipality = "Roma", Corridor = "Hub Roma Est", MetrebusZone = "A", DefaultPlatform = "Banchina 3", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 3, Name = "Roma Termini (Piazza dei Cinquecento - Hub FS)", Type = "TPL", Latitude = 41.9010, Longitude = 12.5008, Municipality = "Roma", Corridor = "Hub Roma Centro", MetrebusZone = "A", DefaultPlatform = "Corsia TPL C2", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 4, Name = "Pantano - Monte Compatri (Capolinea Metro C)", Type = "Cotral", Latitude = 41.8648, Longitude = 12.7076, Municipality = "Monte Compatri", Corridor = "Asse Casilina / Prenestina", MetrebusZone = "A/B", DefaultPlatform = "Banchina Metro C", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 5, Name = "Zagarolo - Stazione FS (Snodo TPL / Cotral)", Type = "Cotral", Latitude = 41.8258, Longitude = 12.8251, Municipality = "Zagarolo", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Piazzale FS Banchina 1", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 6, Name = "Zagarolo - Centro Storico (Piazza Indipendenza)", Type = "TPL", Latitude = 41.8389, Longitude = 12.8315, Municipality = "Zagarolo", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Palina Porta San Martino", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 7, Name = "Zagarolo - Viale Ungheria (Polo Scolastico)", Type = "Cotral", Latitude = 41.8422, Longitude = 12.8284, Municipality = "Zagarolo", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Palina Istituti Superiori", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 8, Name = "Zagarolo - Valle Martella (Piazza Giovanni XXIII)", Type = "TPL", Latitude = 41.8615, Longitude = 12.7538, Municipality = "Zagarolo", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Capolinea Valle Martella", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 9, Name = "Palestrina - Madonna dell'Aquila (Viale Pio XII)", Type = "Cotral", Latitude = 41.8364, Longitude = 12.8887, Municipality = "Palestrina", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Terminal Pio XII", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 10, Name = "Palestrina - Ospedale Coniugi Bernardini", Type = "TPL", Latitude = 41.8321, Longitude = 12.8812, Municipality = "Palestrina", Corridor = "Asse Prenestino", MetrebusZone = "B", DefaultPlatform = "Palina Ingresso Ospedale", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 11, Name = "San Cesareo - Via Casilina / Casello A1", Type = "Cotral", Latitude = 41.8185, Longitude = 12.8012, Municipality = "San Cesareo", Corridor = "Asse Casilina", MetrebusZone = "B", DefaultPlatform = "Palina Casilina km 28", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 12, Name = "Cave - Piazza San Lorenzo", Type = "Cotral", Latitude = 41.8169, Longitude = 12.9318, Municipality = "Cave", Corridor = "Monti Prenestini", MetrebusZone = "C", DefaultPlatform = "Palina San Lorenzo", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 13, Name = "Genazzano - Piazza d'Amico (Castello Colonna)", Type = "Cotral", Latitude = 41.8312, Longitude = 12.9715, Municipality = "Genazzano", Corridor = "Monti Prenestini", MetrebusZone = "C", DefaultPlatform = "Palina Porta Romana", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 14, Name = "Olevano Romano - Piazza Karol Wojtyla", Type = "Cotral", Latitude = 41.8606, Longitude = 13.0319, Municipality = "Olevano Romano", Corridor = "Monti Prenestini", MetrebusZone = "C", DefaultPlatform = "Capolinea Wojtyla", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 15, Name = "Subiaco - Piazza Falcone (Deposito Cotral)", Type = "Cotral", Latitude = 41.9254, Longitude = 13.0912, Municipality = "Subiaco", Corridor = "Valle dell'Aniene", MetrebusZone = "D", DefaultPlatform = "Banchina 1", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 16, Name = "Frascati - Piazza Marconi / Stazione FS", Type = "Cotral", Latitude = 41.8075, Longitude = 12.6806, Municipality = "Frascati", Corridor = "Castelli Romani", MetrebusZone = "B", DefaultPlatform = "Banchina Marconi 2", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 17, Name = "Grottaferrata - Squarciarelli / Corso del Popolo", Type = "Cotral", Latitude = 41.7878, Longitude = 12.6681, Municipality = "Grottaferrata", Corridor = "Castelli Romani", MetrebusZone = "B", DefaultPlatform = "Palina Squarciarelli", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 18, Name = "Marino - Piazza Matteotti (Centro)", Type = "TPL", Latitude = 41.7702, Longitude = 12.6588, Municipality = "Marino", Corridor = "Castelli Romani", MetrebusZone = "B", DefaultPlatform = "Palina Corso Trieste", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 19, Name = "Albano Laziale - Piazza Mazzini (Via Appia)", Type = "Cotral", Latitude = 41.7289, Longitude = 12.6584, Municipality = "Albano Laziale", Corridor = "Castelli Romani", MetrebusZone = "B", DefaultPlatform = "Palina Piazza Mazzini", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 20, Name = "Velletri - Piazza Garibaldi / Stazione FS", Type = "Cotral", Latitude = 41.6852, Longitude = 12.7775, Municipality = "Velletri", Corridor = "Castelli Romani", MetrebusZone = "C", DefaultPlatform = "Terminal Garibaldi B3", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 21, Name = "Rocca Priora - Via Tuscolana / Colle di Fuori", Type = "Cotral", Latitude = 41.7895, Longitude = 12.7618, Municipality = "Rocca Priora", Corridor = "Castelli Romani", MetrebusZone = "B", DefaultPlatform = "Palina Belvedere", HasTapAndGo = true, IsRailHub = false },
            new() { Id = 22, Name = "Tivoli - Largo Saragat (Villa Adriana)", Type = "Cotral", Latitude = 41.9612, Longitude = 12.7964, Municipality = "Tivoli", Corridor = "Asse Tiburtino", MetrebusZone = "B", DefaultPlatform = "Terminal Saragat B2", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 23, Name = "Valmontone - Stazione FS / Casello A1", Type = "Cotral", Latitude = 41.7758, Longitude = 12.9182, Municipality = "Valmontone", Corridor = "Valle del Sacco", MetrebusZone = "C", DefaultPlatform = "Piazzale FS", HasTapAndGo = true, IsRailHub = true },
            new() { Id = 24, Name = "Colleferro - Stazione FS / Largo Oberdan", Type = "Cotral", Latitude = 41.7288, Longitude = 13.0031, Municipality = "Colleferro", Corridor = "Valle del Sacco", MetrebusZone = "C", DefaultPlatform = "Terminal Oberdan B1", HasTapAndGo = true, IsRailHub = true }
        };

        await db.Stops.AddRangeAsync(stops);

        var routes = new List<TransitRoute>
        {
            new() { Id = 1, Code = "ZAG-ANA-01", Agency = "Cotral", Description = "Roma Anagnina - Zagarolo - Palestrina Via Prenestina / A1", Corridor = "Asse Prenestino", ColorHex = "#003399" },
            new() { Id = 2, Code = "PAL-PMM-02", Agency = "Cotral", Description = "Roma Ponte Mammolo - Zagarolo - Palestrina Diretta A24/A1", Corridor = "Asse Prenestino", ColorHex = "#003399" },
            new() { Id = 3, Code = "TPL-ZAG-01", Agency = "Consorzio TPL Locale", Description = "Circolare TPL Zagarolo Stazione FS - Centro Storico - Scuole - Palestrina Osp.", Corridor = "TPL Urbano Zagarolo/Palestrina", ColorHex = "#059669" },
            new() { Id = 4, Code = "TPL-VMA-02", Agency = "Consorzio TPL Locale", Description = "Navetta TPL Zagarolo FS - Valle Martella - Pantano Metro C", Corridor = "TPL Connessione Metro C", ColorHex = "#059669" },
            new() { Id = 5, Code = "PRN-GEN-03", Agency = "Cotral", Description = "Roma Anagnina - Palestrina - Cave - Genazzano - Olevano Romano", Corridor = "Monti Prenestini", ColorHex = "#003399" },
            new() { Id = 6, Code = "SUB-PMM-04", Agency = "Cotral", Description = "Roma Ponte Mammolo - Tivoli - Subiaco (Via Tiburtina / A24)", Corridor = "Valle dell'Aniene", ColorHex = "#003399" },
            new() { Id = 7, Code = "CAS-FRA-05", Agency = "Cotral", Description = "Roma Anagnina - Frascati - Grottaferrata - Rocca Priora", Corridor = "Castelli Romani", ColorHex = "#003399" },
            new() { Id = 8, Code = "CAS-VEL-06", Agency = "Cotral", Description = "Roma Anagnina - Marino - Albano Laziale - Velletri (Via Appia)", Corridor = "Castelli Romani", ColorHex = "#003399" },
            new() { Id = 9, Code = "TPL-CAS-03", Agency = "Consorzio TPL Locale", Description = "Linea TPL Intercomunale Frascati FS - Grottaferrata - Marino - Albano", Corridor = "TPL Castelli Romani", ColorHex = "#059669" },
            new() { Id = 10, Code = "VAL-ANA-07", Agency = "Cotral", Description = "Roma Anagnina - San Cesareo - Valmontone - Colleferro FS", Corridor = "Valle del Sacco", ColorHex = "#003399" },
            new() { Id = 11, Code = "TPL-ROM-EX", Agency = "Consorzio TPL Locale", Description = "Collegamento Rapido Hub Roma Termini - Roma Anagnina - Pantano Metro C", Corridor = "Hub Roma", ColorHex = "#059669" }
        };

        await db.Routes.AddRangeAsync(routes);

        var trips = new List<Trip>();
        int nextTripId = 1;

        void AddBidirectionalSchedule(
            int routeId,
            int stopA,
            int stopB,
            int durationMin,
            string price,
            string platformA,
            string platformB,
            string busModel,
            string viaNotes,
            int[] departureMinutesList,
            bool markPeakSchoolOnly = false)
        {
            foreach (var depMin in departureMinutesList)
            {
                var isSchool = markPeakSchoolOnly && (depMin == 430 || depMin == 450 || depMin == 815 || depMin == 845);
                var depStr = FormatTime(depMin);
                var arrStr = FormatTime(depMin + durationMin);
                var fleetA = $"#{(routeId * 600) + ((nextTripId * 7) % 89) + 10}";

                // Andata: Stop A -> Stop B
                trips.Add(new Trip
                {
                    Id = nextTripId++,
                    RouteId = routeId,
                    DepartureStopId = stopA,
                    ArrivalStopId = stopB,
                    DepartureTime = depStr,
                    ArrivalTime = arrStr,
                    IsSchoolDaysOnly = isSchool,
                    Price = price,
                    Platform = platformA,
                    BusModel = busModel,
                    FleetNumber = fleetA,
                    ViaNotes = viaNotes
                });

                // Ritorno sfalsato di 10 minuti: Stop B -> Stop A
                var retDepMin = (depMin + 10) % 1440;
                var retDepStr = FormatTime(retDepMin);
                var retArrStr = FormatTime(retDepMin + durationMin);
                var fleetB = $"#{(routeId * 600) + ((nextTripId * 11) % 89) + 10}";

                trips.Add(new Trip
                {
                    Id = nextTripId++,
                    RouteId = routeId,
                    DepartureStopId = stopB,
                    ArrivalStopId = stopA,
                    DepartureTime = retDepStr,
                    ArrivalTime = retArrStr,
                    IsSchoolDaysOnly = isSchool,
                    Price = price,
                    Platform = platformB,
                    BusModel = busModel,
                    FleetNumber = fleetB,
                    ViaNotes = viaNotes
                });
            }
        }

        // Fasce orarie dense da inizio servizio (05:15) a fine serata (23:30)
        int[] highFrequencySlots =
        [
            315, 340, 365, 385, 405, 420, 430, 445, 460, 475, 495, 515, 540, 570,
            600, 630, 660, 690, 720, 750, 780, 800, 815, 830, 845, 865, 885, 910,
            940, 970, 995, 1015, 1035, 1055, 1075, 1100, 1125, 1155, 1185, 1215,
            1250, 1290, 1335, 1380, 1410
        ];

        int[] mediumFrequencySlots =
        [
            330, 360, 390, 415, 430, 450, 480, 510, 555, 600, 660, 720, 780,
            815, 845, 875, 915, 960, 1005, 1040, 1080, 1120, 1165, 1210, 1270, 1340, 1400
        ];

        int[] tplShuttleSlots =
        [
            320, 345, 370, 395, 415, 435, 455, 475, 500, 530, 560, 595, 635,
            675, 715, 755, 790, 815, 840, 865, 895, 930, 965, 1000, 1030, 1060,
            1090, 1120, 1155, 1190, 1230, 1275, 1320, 1365
        ];

        // 1. Asse Regina: Zagarolo FS <-> Roma Anagnina (Cotral ZAG-ANA-01)
        AddBidirectionalSchedule(
            routeId: 1, stopA: 5, stopB: 1, durationMin: 36, price: "€2,20",
            platformA: "Piazzale FS Banchina 1", platformB: "Banchina 6 (Corsia Prenestina)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Via Prenestina / Diramazione A1 Sud",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: true);

        // 2. Zagarolo Centro Storico <-> Roma Anagnina (Cotral ZAG-ANA-01)
        AddBidirectionalSchedule(
            routeId: 1, stopA: 6, stopB: 1, durationMin: 40, price: "€2,20",
            platformA: "Palina Porta San Martino", platformB: "Banchina 6 (Corsia Prenestina)",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Zagarolo FS - Prenestina",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        // 3. Palestrina Madonna dell'Aquila <-> Roma Anagnina (Cotral ZAG-ANA-01)
        AddBidirectionalSchedule(
            routeId: 1, stopA: 9, stopB: 1, durationMin: 48, price: "€2,80",
            platformA: "Terminal Viale Pio XII", platformB: "Banchina 7 (Corsia Palestrina)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Via Zagarolo - Casello San Cesareo A1",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: true);

        // 4. Palestrina <-> Zagarolo Stazione FS (Cotral ZAG-ANA-01)
        AddBidirectionalSchedule(
            routeId: 1, stopA: 9, stopB: 5, durationMin: 14, price: "€1,30",
            platformA: "Terminal Viale Pio XII", platformB: "Piazzale FS Banchina 2",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Prenestina Nuova",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        // 5. Zagarolo Polo Scolastico <-> Palestrina / Anagnina (Cotral ZAG-ANA-01)
        AddBidirectionalSchedule(
            routeId: 1, stopA: 7, stopB: 9, durationMin: 12, price: "€1,30",
            platformA: "Palina Polo Scolastico", platformB: "Terminal Viale Pio XII",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Corsa Diretta Scuole - Viale Ungheria",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        // 6. TPL Locale: Zagarolo Stazione FS <-> Zagarolo Centro Storico <-> Scuole <-> Palestrina Ospedale
        AddBidirectionalSchedule(
            routeId: 3, stopA: 5, stopB: 6, durationMin: 8, price: "€1,20",
            platformA: "Capolinea TPL Stazione FS", platformB: "Palina Piazza Indipendenza",
            busModel: "Mercedes Citaro K Ibrido", viaNotes: "Navetta TPL Coincidenza Treni FS",
            departureMinutesList: tplShuttleSlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 3, stopA: 6, stopB: 10, durationMin: 15, price: "€1,50",
            platformA: "Palina Piazza Indipendenza", platformB: "Palina Ingresso CUP Ospedale",
            busModel: "Mercedes Citaro K Ibrido", viaNotes: "Servizio Urbano Zagarolo - Ospedale Palestrina",
            departureMinutesList: tplShuttleSlots, markPeakSchoolOnly: false);

        // 7. TPL Connessione Metro C: Zagarolo FS <-> Valle Martella <-> Pantano Metro C
        AddBidirectionalSchedule(
            routeId: 4, stopA: 5, stopB: 4, durationMin: 22, price: "€1,50",
            platformA: "Piazzale FS Corsia TPL", platformB: "Banchina Interscambio Metro C",
            busModel: "Iveco Urbanway 10m", viaNotes: "Via Valle Martella - Casilina Metro C",
            departureMinutesList: tplShuttleSlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 4, stopA: 8, stopB: 4, durationMin: 11, price: "€1,20",
            platformA: "Piazza Giovanni XXIII", platformB: "Banchina Interscambio Metro C",
            busModel: "Iveco Urbanway 10m", viaNotes: "Collegamento Rapido Metro C Pantano",
            departureMinutesList: tplShuttleSlots, markPeakSchoolOnly: false);

        // 8. Direttissima Ponte Mammolo (Metro B) <-> Zagarolo <-> Palestrina (Cotral PAL-PMM-02)
        AddBidirectionalSchedule(
            routeId: 2, stopA: 9, stopB: 2, durationMin: 44, price: "€2,80",
            platformA: "Terminal Viale Pio XII", platformB: "Banchina 4 (Autostrada A24)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Diretta Autostrada A1 / A24 Tangenziale",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 2, stopA: 5, stopB: 2, durationMin: 35, price: "€2,20",
            platformA: "Piazzale FS Banchina 1", platformB: "Banchina 4 (Autostrada A24)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Diretta A24 Ponte Mammolo Metro B",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: false);

        // 9. Monti Prenestini: Cave / Genazzano / Olevano <-> Palestrina & Roma Anagnina
        AddBidirectionalSchedule(
            routeId: 5, stopA: 12, stopB: 1, durationMin: 56, price: "€3,40",
            platformA: "Palina Piazza San Lorenzo", platformB: "Banchina 7",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Palestrina - San Cesareo A1",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 5, stopA: 13, stopB: 1, durationMin: 62, price: "€3,40",
            platformA: "Palina Porta Romana", platformB: "Banchina 7",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Cave - Palestrina - A1",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 5, stopA: 14, stopB: 9, durationMin: 28, price: "€2,20",
            platformA: "Capolinea Wojtyla", platformB: "Terminal Viale Pio XII",
            busModel: "MAN Lion's Intercity", viaNotes: "Via Genazzano - Cave",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: false);

        // 10. Valle dell'Aniene: Subiaco <-> Tivoli <-> Roma Ponte Mammolo
        AddBidirectionalSchedule(
            routeId: 6, stopA: 15, stopB: 2, durationMin: 65, price: "€3,90",
            platformA: "Banchina 1 Deposito", platformB: "Banchina 2 (Corsia A24 Subiaco)",
            busModel: "Neoplan Skyliner Bipiano", viaNotes: "Diretta A24 Vicovaro - Ponte Mammolo",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 6, stopA: 22, stopB: 2, durationMin: 34, price: "€2,20",
            platformA: "Terminal Saragat B2", platformB: "Banchina 1 (Corsia Tiburtina)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Via Tiburtina Valeria / Settecamini",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        // 11. Castelli Romani: Frascati / Grottaferrata / Rocca Priora / Albano / Velletri <-> Roma Anagnina
        AddBidirectionalSchedule(
            routeId: 7, stopA: 16, stopB: 1, durationMin: 24, price: "€1,30",
            platformA: "Banchina Piazza Marconi", platformB: "Banchina 1 (Corsia Tuscolana)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Via Tuscolana - Vermicino",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 7, stopA: 17, stopB: 1, durationMin: 27, price: "€1,30",
            platformA: "Palina Squarciarelli", platformB: "Banchina 2 (Corsia Castelli)",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Anagnina - Grottaferrata",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 7, stopA: 21, stopB: 1, durationMin: 38, price: "€2,20",
            platformA: "Palina Belvedere", platformB: "Banchina 2",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Via Frascati - Tuscolana",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 8, stopA: 19, stopB: 1, durationMin: 35, price: "€2,20",
            platformA: "Palina Piazza Mazzini", platformB: "Banchina 3 (Corsia Appia)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Via Appia Nuova - Ciampino",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 8, stopA: 20, stopB: 1, durationMin: 52, price: "€2,80",
            platformA: "Terminal Garibaldi B3", platformB: "Banchina 3 (Corsia Appia)",
            busModel: "Neoplan Skyliner Bipiano", viaNotes: "Via Genzano - Albano - Appia",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: true);

        // 12. TPL Castelli Romani: Frascati <-> Grottaferrata <-> Marino <-> Albano
        AddBidirectionalSchedule(
            routeId: 9, stopA: 16, stopB: 18, durationMin: 18, price: "€1,50",
            platformA: "Piazza Marconi Corsia TPL", platformB: "Palina Piazza Matteotti",
            busModel: "Mercedes Citaro K Ibrido", viaNotes: "Via Grottaferrata Squarciarelli",
            departureMinutesList: tplShuttleSlots, markPeakSchoolOnly: false);

        // 13. Valle del Sacco: San Cesareo / Valmontone / Colleferro <-> Roma Anagnina
        AddBidirectionalSchedule(
            routeId: 10, stopA: 11, stopB: 1, durationMin: 28, price: "€2,20",
            platformA: "Palina Casilina km 28", platformB: "Banchina 5 (Corsia Casilina)",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Diretta Autostrada A1 Roma Sud",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        AddBidirectionalSchedule(
            routeId: 10, stopA: 23, stopB: 1, durationMin: 42, price: "€2,80",
            platformA: "Piazzale FS Valmontone", platformB: "Banchina 5",
            busModel: "Iveco Crossway Line 12m", viaNotes: "Diretta Casello Valmontone A1 - Anagnina",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        AddBidirectionalSchedule(
            routeId: 10, stopA: 24, stopB: 1, durationMin: 54, price: "€3,40",
            platformA: "Terminal Oberdan B1", platformB: "Banchina 5",
            busModel: "Solaris InterUrbino 12m", viaNotes: "Diretta A1 Colleferro - Roma Anagnina",
            departureMinutesList: mediumFrequencySlots, markPeakSchoolOnly: true);

        // 14. Collegamento Hub Roma Termini <-> Roma Anagnina <-> Pantano Metro C
        AddBidirectionalSchedule(
            routeId: 11, stopA: 3, stopB: 1, durationMin: 25, price: "€1,50",
            platformA: "Corsia TPL C2 Termini", platformB: "Banchina Arrivi Metro A",
            busModel: "Solaris Urbino 18m Elettrico", viaNotes: "Servizio Integrato Metrebus Roma",
            departureMinutesList: highFrequencySlots, markPeakSchoolOnly: false);

        await db.Trips.AddRangeAsync(trips);

        var alerts = new List<NetworkAlert>
        {
            new()
            {
                Id = 1,
                Title = "Tap&Go Contactless Attivo su tutta la flotta Cotral e TPL Partner",
                Category = "Tap&Go",
                Severity = "success",
                AffectedCorridor = "Rete Regionale Lazio",
                AffectedRouteCode = "TUTTE",
                Description = "È possibile pagare il biglietto a bordo avvicinando carta Mastercard, Visa o smartphone/smartwatch al validatore verde. Nessuna maggiorazione rispetto alla tariffa ordinaria Metrebus.",
                UpdatedAtText = "Servizio Attivo 24/7",
                IsActive = true
            },
            new()
            {
                Id = 2,
                Title = "Rallentamenti Diramazione Roma Sud / Raccordo Anagnina (Fascia Pendolari)",
                Category = "Ritardo",
                Severity = "warning",
                AffectedCorridor = "Asse Prenestino / Casilina",
                AffectedRouteCode = "ZAG-ANA-01",
                Description = "Per traffico intenso in ingresso a Roma tra lo svincolo GRA e il Terminal Anagnina, le corse provenienti da Zagarolo, Palestrina e San Cesareo possono registrare scostamenti di +3/+5 minuti.",
                UpdatedAtText = "Aggiornato 6 min fa",
                IsActive = true
            },
            new()
            {
                Id = 3,
                Title = "Zagarolo Centro Storico: Navetta TPL sincronizzata con i treni FL6",
                Category = "Servizio Regolare",
                Severity = "info",
                AffectedCorridor = "TPL Urbano Zagarolo/Palestrina",
                AffectedRouteCode = "TPL-ZAG-01",
                Description = "Le corse della linea TPL-ZAG-01 attendono in Piazzale Stazione FS l'arrivo dei treni regionali da Roma Termini con banchina dedicata di interscambio rapido.",
                UpdatedAtText = "Aggiornato 18 min fa",
                IsActive = true
            },
            new()
            {
                Id = 4,
                Title = "Potenziamento Corse Scolastiche Polo Viale Ungheria (Zagarolo) e Frascati",
                Category = "Scolastico",
                Severity = "info",
                AffectedCorridor = "Asse Prenestino & Castelli",
                AffectedRouteCode = "ZAG-ANA-01",
                Description = "Attive le corse bis nelle fasce 07:10-08:00 e 13:35-14:15 con autobus da 12 metri e bipiano Neoplan Skyliner sulle direttrici Palestrina-Zagarolo e Velletri-Anagnina.",
                UpdatedAtText = "Orario Invernale Scolastico",
                IsActive = true
            },
            new()
            {
                Id = 5,
                Title = "Modifica Viabilità Via Prenestina km 34 (Comune di Palestrina)",
                Category = "Deviazione",
                Severity = "warning",
                AffectedCorridor = "Asse Prenestino",
                AffectedRouteCode = "PRN-GEN-03",
                Description = "Cantiere stradale temporaneo in prossimità del bivio Quadrelle: le corse per Cave e Genazzano effettuano transito su Viale Pio XII mantenendo invariate tutte le fermate.",
                UpdatedAtText = "Aggiornato 35 min fa",
                IsActive = true
            }
        };

        await db.Alerts.AddRangeAsync(alerts);
        await db.SaveChangesAsync();
    }

    private static string FormatTime(int totalMinutes)
    {
        var normalized = ((totalMinutes % 1440) + 1440) % 1440;
        return $"{(normalized / 60):D2}:{(normalized % 60):D2}";
    }
}

