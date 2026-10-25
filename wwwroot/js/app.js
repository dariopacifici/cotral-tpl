/**
 * LazioMover - Frontend Mobile-First Application Engine
 * Stack: .NET 10 REST API + SQLite + Tailwind CSS + Leaflet Maps
 */

const state = {
  activeTab: 'search',
  allStops: [],
  allRoutes: [],
  currentSolutions: [],
  selectedAgency: 'ALL',
  includeSchoolOnly: true,
  customReferenceTime: null, // null = usa l'ora reale corrente
  gps: {
    lat: 41.8258,
    lon: 12.8251,
    label: 'Zagarolo - Stazione FS',
    radius: 3000
  },
  activeBoardStopId: null,
  favoriteRoutes: [],
  favoriteStops: [],
  nearbyMap: null,
  nearbyMarkersLayer: null,
  detailMap: null
};

const STORAGE_KEYS = {
  THEME: 'laziomover_theme',
  FAV_ROUTES: 'laziomover_fav_routes_v1',
  FAV_STOPS: 'laziomover_fav_stops_v1'
};

document.addEventListener('DOMContentLoaded', async () => {
  initTheme();
  loadFavoritesFromStorage();
  initClockAndTimeControls();
  bindNavigationEvents();
  bindSearchEvents();
  bindNearbyEvents();
  bindModalEvents();

  await loadInitialStopsAndRoutes();
  await executeTripSearch();
  loadNetworkStatusAndAlerts();

  // Aggiorna automaticamente i countdown ogni 30 secondi
  setInterval(() => {
    updateHeaderClock();
    if (state.activeTab === 'favorites') {
      renderFavoritesSection();
    }
  }, 30000);
});

/* ==========================================
   1. GESTIONE TEMA DARK / LIGHT
   ========================================== */
function initTheme() {
  const saved = localStorage.getItem(STORAGE_KEYS.THEME);
  const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
  const isDark = saved ? saved === 'dark' : prefersDark;

  document.documentElement.classList.toggle('dark', isDark);
  updateThemeIcon(isDark);

  document.getElementById('btn-theme-toggle')?.addEventListener('click', () => {
    const nowDark = document.documentElement.classList.toggle('dark');
    localStorage.setItem(STORAGE_KEYS.THEME, nowDark ? 'dark' : 'light');
    updateThemeIcon(nowDark);
  });
}

function updateThemeIcon(isDark) {
  const icon = document.getElementById('theme-icon');
  if (!icon) return;
  icon.className = isDark
    ? 'fa-solid fa-sun text-sm text-amber-300'
    : 'fa-solid fa-moon text-sm text-amber-200';
}

/* ==========================================
   2. OROLOGIO LIVE E SIMULATORE FASCIA ORARIA
   ========================================== */
function initClockAndTimeControls() {
  updateHeaderClock();

  const btnTimeMode = document.getElementById('btn-time-mode');
  const simBar = document.getElementById('time-simulator-bar');
  const timeInput = document.getElementById('custom-time-input');

  btnTimeMode?.addEventListener('click', () => {
    simBar?.classList.toggle('hidden');
  });

  timeInput?.addEventListener('change', (e) => {
    if (e.target.value) {
      setReferenceTime(e.target.value);
    }
  });

  document.querySelectorAll('.preset-time-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      const val = btn.getAttribute('data-preset-time');
      if (val === 'NOW') {
        setReferenceTime(null);
      } else {
        setReferenceTime(val);
      }
    });
  });
}

function getEffectiveTimeStr() {
  if (state.customReferenceTime) {
    return state.customReferenceTime;
  }
  const now = new Date();
  return `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
}

function updateHeaderClock() {
  const clockEl = document.getElementById('header-clock-display');
  const badgeEl = document.getElementById('search-active-time-badge');
  const timeInput = document.getElementById('custom-time-input');

  const effective = getEffectiveTimeStr();
  if (clockEl) {
    clockEl.textContent = state.customReferenceTime ? `${effective} (SIM)` : effective;
  }
  if (badgeEl) {
    badgeEl.textContent = state.customReferenceTime
      ? `Simulazione Oraria: ${effective}`
      : `Partenze da ora (${effective})`;
  }
  if (timeInput && !timeInput.value) {
    timeInput.value = effective;
  }
}

function setReferenceTime(timeStr) {
  state.customReferenceTime = timeStr;
  const timeInput = document.getElementById('custom-time-input');
  if (timeInput) {
    timeInput.value = getEffectiveTimeStr();
  }
  updateHeaderClock();
  executeTripSearch();
  if (state.activeTab === 'nearby') {
    loadNearbyStops();
  } else if (state.activeTab === 'favorites') {
    renderFavoritesSection();
  }
  showToast(timeStr ? `Orario impostato alle ${timeStr}` : 'Ripristinata ora reale corrente');
}

/* ==========================================
   3. NAVIGAZIONE TABS (BOTTOM BAR + DESKTOP)
   ========================================== */
function bindNavigationEvents() {
  document.querySelectorAll('.nav-tab-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      const target = btn.getAttribute('data-tab-target');
      if (target) switchTab(target);
    });
  });
}

function switchTab(tabName) {
  state.activeTab = tabName;

  document.querySelectorAll('.tab-panel').forEach((panel) => {
    panel.classList.toggle('hidden', panel.id !== `tab-${tabName}`);
  });

  // Aggiorna stato bottoni mobile e desktop
  document.querySelectorAll('.nav-tab-btn').forEach((btn) => {
    const isTarget = btn.getAttribute('data-tab-target') === tabName;
    const isDesktop = btn.closest('header') !== null;

    if (isDesktop) {
      btn.className = isTarget
        ? 'nav-tab-btn px-4 py-1.5 rounded-lg text-xs font-bold flex items-center gap-2 transition bg-white text-cotral-600 shadow-sm'
        : 'nav-tab-btn px-4 py-1.5 rounded-lg text-xs font-bold flex items-center gap-2 transition text-blue-100 hover:bg-white/10';
    } else {
      btn.className = isTarget
        ? 'nav-tab-btn relative flex flex-col items-center justify-center gap-1 text-cotral-600 dark:text-blue-400 font-bold'
        : 'nav-tab-btn relative flex flex-col items-center justify-center gap-1 text-slate-500 dark:text-slate-400 font-semibold';
    }
  });

  if (tabName === 'nearby') {
    initOrRefreshNearbyMap();
    loadNearbyStops();
  } else if (tabName === 'favorites') {
    renderFavoritesSection();
  } else if (tabName === 'alerts') {
    loadNetworkStatusAndAlerts();
  }
}

/* ==========================================
   4. CARICAMENTO FERMATE E RICERCA TRATTE
   ========================================== */
async function loadInitialStopsAndRoutes() {
  try {
    const [stopsRes, routesRes] = await Promise.all([
      fetch('/api/stops/search'),
      fetch('/api/routes')
    ]);
    state.allStops = await stopsRes.json();
    state.allRoutes = await routesRes.json();

    populateStopSelects(5, 1); // Default: Zagarolo FS (5) -> Roma Anagnina (1)
    renderRoutesDirectory();
  } catch (err) {
    console.error('Errore caricamento fermate:', err);
  }
}

function populateStopSelects(defaultFromId, defaultToId) {
  const fromSelect = document.getElementById('select-from-stop');
  const toSelect = document.getElementById('select-to-stop');
  if (!fromSelect || !toSelect) return;

  // Raggruppa per Corridoio territoriale per una selezione ordinata e immediata
  const groups = {};
  state.allStops.forEach((s) => {
    const key = s.corridor || 'Altre Fermate';
    if (!groups[key]) groups[key] = [];
    groups[key].push(s);
  });

  const buildOptionsHtml = (selectedId) =>
    Object.entries(groups)
      .map(([corridor, stops]) => {
        const opts = stops
          .map((s) => {
            const badge = s.type === 'TPL' ? '[TPL]' : '[COTRAL]';
            const sel = s.id === selectedId ? 'selected' : '';
            return `<option value="${s.id}" ${sel}>${badge} ${escapeHtml(s.name)}</option>`;
          })
          .join('');
        return `<optgroup label="${escapeHtml(corridor)}">${opts}</optgroup>`;
      })
      .join('');

  fromSelect.innerHTML = buildOptionsHtml(defaultFromId);
  toSelect.innerHTML = buildOptionsHtml(defaultToId);
}

function bindSearchEvents() {
  const fromSelect = document.getElementById('select-from-stop');
  const toSelect = document.getElementById('select-to-stop');
  const swapBtn = document.getElementById('btn-swap-stops');
  const searchBtn = document.getElementById('btn-execute-search');
  const schoolChk = document.getElementById('chk-school-days');
  const saveFavBtn = document.getElementById('btn-save-current-favorite');

  fromSelect?.addEventListener('change', () => executeTripSearch());
  toSelect?.addEventListener('change', () => executeTripSearch());

  swapBtn?.addEventListener('click', () => {
    swapBtn.classList.toggle('rotated');
    const temp = fromSelect.value;
    fromSelect.value = toSelect.value;
    toSelect.value = temp;
    executeTripSearch();
  });

  searchBtn?.addEventListener('click', () => executeTripSearch());

  schoolChk?.addEventListener('change', (e) => {
    state.includeSchoolOnly = e.target.checked;
    executeTripSearch();
  });

  document.querySelectorAll('.agency-filter-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      state.selectedAgency = btn.getAttribute('data-agency-filter') || 'ALL';
      document.querySelectorAll('.agency-filter-btn').forEach((b) => {
        const active = b.getAttribute('data-agency-filter') === state.selectedAgency;
        b.className = active
          ? 'agency-filter-btn px-2.5 py-1 rounded-lg text-xs font-bold bg-white dark:bg-slate-700 text-slate-900 dark:text-white shadow-sm transition'
          : 'agency-filter-btn px-2.5 py-1 rounded-lg text-xs font-bold text-slate-600 dark:text-slate-300 hover:text-slate-900 transition';
      });
      executeTripSearch();
    });
  });

  // Quick Commuter Chips
  document.querySelectorAll('.quick-route-chip').forEach((chip) => {
    chip.addEventListener('click', () => {
      const fId = chip.getAttribute('data-quick-from');
      const tId = chip.getAttribute('data-quick-to');
      if (fromSelect && toSelect && fId && tId) {
        // Se la stessa tratta è già attiva, la inverte (comodissimo per Andata/Ritorno!)
        if (fromSelect.value === fId && toSelect.value === tId) {
          fromSelect.value = tId;
          toSelect.value = fId;
        } else {
          fromSelect.value = fId;
          toSelect.value = tId;
        }
        executeTripSearch();
      }
    });
  });

  saveFavBtn?.addEventListener('click', () => {
    const fromId = parseInt(fromSelect.value, 10);
    const toId = parseInt(toSelect.value, 10);
    toggleFavoriteRoute(fromId, toId);
  });

  // Ricerca rapida fermate / Palina Elettronica (/api/stops/search?query=...)
  const stopSearchInput = document.getElementById('input-quick-stop-search');
  const clearStopBtn = document.getElementById('btn-clear-stop-search');
  const resultsGrid = document.getElementById('quick-stop-search-results');

  stopSearchInput?.addEventListener('input', async (e) => {
    const q = e.target.value.trim();
    clearStopBtn?.classList.toggle('hidden', q.length === 0);
    if (q.length < 2) {
      resultsGrid?.classList.add('hidden');
      return;
    }

    const res = await fetch(`/api/stops/search?query=${encodeURIComponent(q)}`);
    const stops = await res.json();
    renderQuickStopSearchResults(stops);
  });

  clearStopBtn?.addEventListener('click', () => {
    if (stopSearchInput) stopSearchInput.value = '';
    clearStopBtn.classList.add('hidden');
    resultsGrid?.classList.add('hidden');
  });
}

function renderQuickStopSearchResults(stops) {
  const grid = document.getElementById('quick-stop-search-results');
  if (!grid) return;

  if (!stops || stops.length === 0) {
    grid.innerHTML = `<div class="col-span-full text-xs text-slate-500 p-2">Nessuna fermata trovata.</div>`;
    grid.classList.remove('hidden');
    return;
  }

  grid.innerHTML = stops
    .slice(0, 6)
    .map((s) => {
      const isTpl = s.type === 'TPL';
      const badgeClass = isTpl
        ? 'bg-emerald-600 text-white'
        : 'bg-cotral-600 text-white';

      return `
        <button type="button" onclick="openStopBoardModal(${s.id})"
          class="flex items-center justify-between p-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/80 hover:bg-blue-50 dark:hover:bg-slate-800 border border-slate-200 dark:border-slate-700 text-left transition group">
          <div class="min-w-0 pr-2">
            <div class="flex items-center gap-1.5">
              <span class="px-1.5 py-0.2 rounded text-[10px] font-extrabold ${badgeClass}">${escapeHtml(s.type)}</span>
              <span class="text-[10px] text-slate-400 font-semibold">${escapeHtml(s.municipality)} • Zona ${escapeHtml(s.metrebusZone)}</span>
            </div>
            <div class="text-xs font-bold text-slate-800 dark:text-slate-100 truncate mt-0.5 group-hover:text-cotral-600 dark:group-hover:text-blue-400">
              ${escapeHtml(s.name)}
            </div>
          </div>
          <div class="w-7 h-7 rounded-lg bg-slate-200/70 dark:bg-slate-700 flex items-center justify-center text-amber-500 shrink-0">
            <i class="fa-solid fa-tv text-xs"></i>
          </div>
        </button>
      `;
    })
    .join('');

  grid.classList.remove('hidden');
}

async function executeTripSearch() {
  const fromSelect = document.getElementById('select-from-stop');
  const toSelect = document.getElementById('select-to-stop');
  const container = document.getElementById('trips-results-container');
  const countBadge = document.getElementById('results-count-badge');
  const heading = document.getElementById('results-heading');
  const subheading = document.getElementById('results-subheading');

  if (!fromSelect || !toSelect || !container) return;

  const fromId = fromSelect.value || '5';
  const toId = toSelect.value || '1';
  const timeParam = getEffectiveTimeStr();

  const fromStopObj = state.allStops.find((s) => String(s.id) === String(fromId));
  const toStopObj = state.allStops.find((s) => String(s.id) === String(toId));

  if (heading && fromStopObj && toStopObj) {
    heading.textContent = `${fromStopObj.municipality || fromStopObj.name} → ${toStopObj.municipality || toStopObj.name}`;
  }
  if (subheading && fromStopObj && toStopObj) {
    subheading.textContent = `Da ${fromStopObj.name} a ${toStopObj.name}`;
  }

  container.innerHTML = `
    <div class="bg-white dark:bg-slate-900 rounded-2xl p-8 text-center border border-slate-200 dark:border-slate-800">
      <i class="fa-solid fa-circle-notch fa-spin text-2xl text-cotral-600 mb-2"></i>
      <p class="text-xs font-semibold text-slate-500">Interrogazione orari e telemetria SQLite in corso...</p>
    </div>
  `;

  try {
    const url = `/api/trips/search?from=${encodeURIComponent(fromId)}&to=${encodeURIComponent(toId)}&time=${encodeURIComponent(timeParam)}&includeSchoolOnly=${state.includeSchoolOnly}&agency=${encodeURIComponent(state.selectedAgency)}`;
    const res = await fetch(url);
    const solutions = await res.json();
    state.currentSolutions = solutions;

    if (countBadge) {
      countBadge.textContent = `${solutions.length} soluzioni`;
    }

    renderTripSolutions(solutions);
  } catch (err) {
    console.error('Errore ricerca corse:', err);
    container.innerHTML = `
      <div class="bg-red-50 dark:bg-red-950/40 text-red-700 dark:text-red-300 p-4 rounded-2xl text-xs font-bold">
        Errore nella comunicazione con il server .NET 10. Riprova tra qualche istante.
      </div>
    `;
  }
}

function renderTripSolutions(solutions) {
  const container = document.getElementById('trips-results-container');
  if (!container) return;

  if (!solutions || solutions.length === 0) {
    container.innerHTML = `
      <div class="bg-white dark:bg-slate-900 rounded-2xl p-6 text-center border border-slate-200 dark:border-slate-800 space-y-2">
        <div class="w-12 h-12 rounded-full bg-slate-100 dark:bg-slate-800 mx-auto flex items-center justify-center text-slate-400">
          <i class="fa-solid fa-bus-simple text-xl"></i>
        </div>
        <h4 class="text-sm font-extrabold text-slate-700 dark:text-slate-200">
          Nessuna corsa diretta o coincidenza immediata per questo filtro
        </h4>
        <p class="text-xs text-slate-500 max-w-md mx-auto">
          Prova a selezionare "Tutte" nel filtro Agenzia o scegli uno snodo principale come <strong>Zagarolo Stazione FS</strong> o <strong>Roma Anagnina</strong>.
        </p>
      </div>
    `;
    return;
  }

  container.innerHTML = solutions
    .map((sol, idx) => {
      const isImminent = sol.minutesUntilDeparture >= 0 && sol.minutesUntilDeparture <= 15;
      const isTplPrimary = sol.primaryAgency.toLowerCase().includes('tpl') && !sol.primaryAgency.toLowerCase().includes('cotral');
      const isIntegrated = !sol.isDirect;

      let agencyBadgeHtml = '';
      if (isIntegrated) {
        agencyBadgeHtml = `
          <span class="px-2.5 py-0.5 rounded-md text-[11px] font-extrabold bg-gradient-to-r from-emerald-600 to-cotral-600 text-white shadow-sm">
            <i class="fa-solid fa-shuffle mr-1"></i> ${escapeHtml(sol.summaryTitle)} (1 Cambio)
          </span>
        `;
      } else if (isTplPrimary) {
        agencyBadgeHtml = `
          <span class="px-2.5 py-0.5 rounded-md text-[11px] font-extrabold bg-emerald-600 text-white">
            <i class="fa-solid fa-van-shuttle mr-1"></i> TPL LOCALE • ${escapeHtml(sol.legs[0].routeCode)}
          </span>
        `;
      } else {
        agencyBadgeHtml = `
          <span class="px-2.5 py-0.5 rounded-md text-[11px] font-extrabold bg-cotral-600 text-white">
            <i class="fa-solid fa-bus mr-1"></i> COTRAL • ${escapeHtml(sol.legs[0].routeCode)}
          </span>
        `;
      }

      const countdownText = formatCountdownBadgeText(sol.minutesUntilDeparture);
      const countdownClass = isImminent
        ? 'bg-cotral-red text-white imminent-pulse-red'
        : sol.minutesUntilDeparture <= 35
        ? 'bg-emerald-600 text-white'
        : 'bg-slate-800 dark:bg-slate-700 text-white';

      const statusBadgeClass = sol.delayMinutes > 0
        ? 'bg-amber-100 dark:bg-amber-950/70 text-amber-800 dark:text-amber-300 border-amber-300 dark:border-amber-800'
        : 'bg-emerald-50 dark:bg-emerald-950/50 text-emerald-700 dark:text-emerald-300 border-emerald-200 dark:border-emerald-800';

      const firstLeg = sol.legs[0];
      const schoolBadge = sol.isSchoolDaysOnly
        ? `<span class="px-2 py-0.5 rounded text-[10px] font-bold bg-amber-100 dark:bg-amber-950 text-amber-800 dark:text-amber-300">🎒 Scolastica</span>`
        : `<span class="px-2 py-0.5 rounded text-[10px] font-semibold bg-slate-100 dark:bg-slate-800 text-slate-600 dark:text-slate-400">Feriale Lun-Sab</span>`;

      const interchangeInfoHtml = !sol.isDirect
        ? `
          <div class="mt-2.5 px-3 py-2 rounded-xl bg-amber-50/90 dark:bg-slate-800/90 border border-amber-200 dark:border-slate-700 flex items-center justify-between text-xs">
            <div class="flex items-center gap-2 text-amber-900 dark:text-amber-300 font-semibold">
              <i class="fa-solid fa-person-walking-arrow-right"></i>
              <span>Cambio a <strong>${escapeHtml(sol.interchangeStopName)}</strong> (attesa ${sol.transferWaitMinutes} min)</span>
            </div>
            <span class="text-[11px] font-bold text-slate-600 dark:text-slate-400">${escapeHtml(sol.legs[0].arrivalTime)} → ${escapeHtml(sol.legs[1].departureTime)}</span>
          </div>
        `
        : '';

      return `
        <article class="bg-white dark:bg-slate-900 rounded-2xl shadow-sm hover:shadow-md border ${
          idx === 0 ? 'border-cotral-500/70 dark:border-blue-500/60 ring-1 ring-cotral-500/20' : 'border-slate-200/90 dark:border-slate-800'
        } p-4 transition">
          <!-- Top Bar: Agency Badge + School + Countdown -->
          <div class="flex flex-wrap items-center justify-between gap-2 mb-3">
            <div class="flex flex-wrap items-center gap-1.5">
              ${agencyBadgeHtml}
              ${schoolBadge}
              <span class="px-2 py-0.5 rounded border text-[10px] font-bold ${statusBadgeClass}">
                <i class="fa-solid fa-satellite-dish mr-1"></i>${escapeHtml(sol.realtimeStatus)}
              </span>
            </div>

            <div class="flex items-center gap-2">
              <span class="px-2.5 py-1 rounded-xl text-xs font-extrabold ${countdownClass}">
                <i class="fa-regular fa-clock mr-1"></i>${countdownText}
              </span>
            </div>
          </div>

          <!-- Main Timeline Row: Departure -> Duration -> Arrival + Price -->
          <div class="grid grid-cols-12 items-center gap-2">
            <!-- Orario e Fermata Partenza -->
            <div class="col-span-4 sm:col-span-4">
              <div class="text-xl sm:text-2xl font-extrabold font-mono tracking-tight text-slate-900 dark:text-white">
                ${escapeHtml(sol.departureTime)}
              </div>
              <div class="text-xs font-bold text-slate-700 dark:text-slate-300 truncate" title="${escapeHtml(sol.departureStopName)}">
                ${escapeHtml(sol.departureStopName)}
              </div>
              <div class="text-[11px] text-cotral-600 dark:text-blue-400 font-semibold mt-0.5">
                <i class="fa-solid fa-signs-post mr-1"></i>${escapeHtml(firstLeg.platform)}
              </div>
            </div>

            <!-- Freccia e Durata -->
            <div class="col-span-4 sm:col-span-4 flex flex-col items-center justify-center px-1">
              <span class="text-[11px] font-bold text-slate-500 dark:text-slate-400">${sol.totalDurationMinutes} min</span>
              <div class="w-full flex items-center my-1">
                <span class="w-2 h-2 rounded-full bg-cotral-600"></span>
                <div class="flex-1 h-0.5 bg-gradient-to-r from-cotral-600 to-emerald-500 mx-1"></div>
                <i class="fa-solid fa-bus-simple text-xs text-cotral-600 dark:text-blue-400"></i>
              </div>
              <span class="text-[10px] text-slate-400 truncate max-w-full">${escapeHtml(firstLeg.viaNotes)}</span>
            </div>

            <!-- Orario, Fermata Arrivo e Tariffa -->
            <div class="col-span-4 sm:col-span-4 text-right">
              <div class="flex items-center justify-end gap-2">
                <span class="text-xl sm:text-2xl font-extrabold font-mono tracking-tight text-slate-900 dark:text-white">
                  ${escapeHtml(sol.arrivalTime)}
                </span>
                <span class="px-2 py-0.5 rounded-lg bg-emerald-100 dark:bg-emerald-950 text-emerald-800 dark:text-emerald-300 text-xs font-extrabold">
                  ${escapeHtml(sol.totalPrice)}
                </span>
              </div>
              <div class="text-xs font-bold text-slate-700 dark:text-slate-300 truncate" title="${escapeHtml(sol.arrivalStopName)}">
                ${escapeHtml(sol.arrivalStopName)}
              </div>
              <div class="text-[11px] text-emerald-600 dark:text-emerald-400 font-semibold mt-0.5">
                <i class="fa-solid fa-wifi rotate-90 mr-1"></i>Tap&amp;Go Attivo
              </div>
            </div>
          </div>

          ${interchangeInfoHtml}

          <!-- Bottom Telemetry & Action Bar -->
          <div class="mt-3 pt-2.5 border-t border-slate-100 dark:border-slate-800 flex flex-wrap items-center justify-between gap-2 text-[11px] text-slate-500 dark:text-slate-400">
            <div class="flex flex-wrap items-center gap-3">
              <span>
                <i class="fa-solid fa-bus text-slate-400 mr-1"></i>
                <strong>${escapeHtml(firstLeg.busModel)}</strong> (${escapeHtml(firstLeg.fleetNumber)})
              </span>
              <span>
                <i class="fa-solid fa-users text-slate-400 mr-1"></i>
                ${escapeHtml(firstLeg.occupancyLevel)}
              </span>
            </div>

            <div class="flex items-center gap-2 ml-auto">
              <button type="button" onclick="openStopBoardModal(${firstLeg.departureStopId})"
                class="px-2.5 py-1 rounded-lg bg-slate-100 dark:bg-slate-800 hover:bg-slate-200 dark:hover:bg-slate-700 text-slate-700 dark:text-slate-200 font-bold transition">
                <i class="fa-solid fa-tv text-amber-500 mr-1"></i>Palina
              </button>
              <button type="button" onclick="openTripDetailModal('${sol.solutionId}')"
                class="px-3 py-1 rounded-lg bg-cotral-50 dark:bg-slate-800 hover:bg-cotral-600 hover:text-white text-cotral-600 dark:text-blue-300 font-bold transition">
                <i class="fa-solid fa-map-location-dot mr-1"></i>Mappa &amp; Dettagli
              </button>
            </div>
          </div>
        </article>
      `;
    })
    .join('');
}

/* ==========================================
   5. GEOLOCALIZZAZIONE GPS E BUS NELLE VICINANZE
   ========================================== */
function bindNearbyEvents() {
  const locateBtn = document.getElementById('btn-locate-me');
  const radiusSelect = document.getElementById('select-nearby-radius');

  radiusSelect?.addEventListener('change', (e) => {
    state.gps.radius = parseInt(e.target.value, 10) || 3000;
    loadNearbyStops();
  });

  locateBtn?.addEventListener('click', () => {
    const statusText = document.getElementById('gps-status-text');
    if (!navigator.geolocation) {
      showToast('Geolocalizzazione non supportata dal browser');
      return;
    }

    if (statusText) {
      statusText.textContent = 'Acquisizione coordinate GPS smartphone in corso...';
    }

    navigator.geolocation.getCurrentPosition(
      (pos) => {
        state.gps.lat = pos.coords.latitude;
        state.gps.lon = pos.coords.longitude;
        state.gps.label = 'La tua posizione GPS attuale';
        loadNearbyStops();
        showToast('Posizione GPS aggiornata!');
      },
      () => {
        // In caso di permesso negato o test da PC fuori dal Lazio, usa il preset selezionato
        if (statusText) {
          statusText.textContent = `GPS non autorizzato o fuori area: simulazione attiva su ${state.gps.label}`;
        }
        loadNearbyStops();
        showToast(`Simulazione GPS su ${state.gps.label}`);
      },
      { enableHighAccuracy: true, timeout: 6000 }
    );
  });

  document.querySelectorAll('.gps-preset-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      const lat = parseFloat(btn.getAttribute('data-gps-lat'));
      const lon = parseFloat(btn.getAttribute('data-gps-lon'));
      const label = btn.getAttribute('data-gps-label') || 'Posizione Lazio';

      state.gps.lat = lat;
      state.gps.lon = lon;
      state.gps.label = label;

      document.querySelectorAll('.gps-preset-btn').forEach((b) => {
        const isCurrent = b === btn;
        b.className = isCurrent
          ? 'gps-preset-btn shrink-0 px-3 py-1.5 rounded-xl text-xs font-bold bg-cotral-600 text-white shadow-sm transition'
          : 'gps-preset-btn shrink-0 px-3 py-1.5 rounded-xl text-xs font-bold bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-200 hover:bg-cotral-600 hover:text-white transition';
      });

      loadNearbyStops();
    });
  });
}

function initOrRefreshNearbyMap() {
  const mapEl = document.getElementById('nearby-map');
  if (!mapEl || typeof L === 'undefined') return;

  if (!state.nearbyMap) {
    state.nearbyMap = L.map('nearby-map').setView([state.gps.lat, state.gps.lon], 13);
    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 18,
      attribution: '&copy; OpenStreetMap contributors'
    }).addTo(state.nearbyMap);
    state.nearbyMarkersLayer = L.layerGroup().addTo(state.nearbyMap);
  }

  setTimeout(() => {
    state.nearbyMap.invalidateSize();
  }, 150);
}

async function loadNearbyStops() {
  const container = document.getElementById('nearby-stops-container');
  const badge = document.getElementById('nearby-count-badge');
  const statusText = document.getElementById('gps-status-text');

  if (!container) return;

  if (statusText) {
    statusText.textContent = `Centro ricerca: ${state.gps.label} (${state.gps.lat.toFixed(4)}, ${state.gps.lon.toFixed(4)}) • Raggio ${(state.gps.radius / 1000).toFixed(1)} km`;
  }

  try {
    const timeParam = getEffectiveTimeStr();
    const url = `/api/stops/nearby?lat=${state.gps.lat}&lon=${state.gps.lon}&radius=${state.gps.radius}&time=${encodeURIComponent(timeParam)}`;
    const res = await fetch(url);
    const nearbyStops = await res.json();

    if (badge) {
      badge.textContent = `${nearbyStops.length} fermate vicine`;
    }

    updateNearbyMapMarkers(nearbyStops);
    renderNearbyStopCards(nearbyStops);
  } catch (err) {
    console.error('Errore caricamento fermate vicine:', err);
  }
}

function updateNearbyMapMarkers(nearbyStops) {
  if (!state.nearbyMap || !state.nearbyMarkersLayer || typeof L === 'undefined') return;

  state.nearbyMarkersLayer.clearLayers();

  // Cerchio raggio GPS e marker utente
  L.circle([state.gps.lat, state.gps.lon], {
    radius: state.gps.radius,
    color: '#003399',
    fillColor: '#3b82f6',
    fillOpacity: 0.1,
    weight: 2
  }).addTo(state.nearbyMarkersLayer);

  const userIcon = L.divIcon({
    className: 'custom-gps-user',
    html: `<div style="width:18px;height:18px;border-radius:50%;background:#E60000;border:3px solid #fff;box-shadow:0 0 10px rgba(230,0,0,0.8);"></div>`,
    iconSize: [18, 18],
    iconAnchor: [9, 9]
  });

  L.marker([state.gps.lat, state.gps.lon], { icon: userIcon })
    .bindPopup(`<strong>📍 ${escapeHtml(state.gps.label)}</strong><br/>Posizione GPS di riferimento`)
    .addTo(state.nearbyMarkersLayer);

  nearbyStops.forEach((s) => {
    const bg = s.type === 'TPL' ? '#059669' : '#003399';
    const stopIcon = L.divIcon({
      className: 'custom-stop-pin',
      html: `<div style="width:28px;height:28px;border-radius:8px;background:${bg};color:#fff;display:flex;align-items:center;justify-content:center;border:2px solid #fff;box-shadow:0 3px 8px rgba(0,0,0,0.35);font-size:12px;"><i class="fa-solid fa-bus"></i></div>`,
      iconSize: [28, 28],
      iconAnchor: [14, 14]
    });

    const nextBusInfo = s.nextDepartures && s.nextDepartures.length > 0
      ? `<br/><span style="color:#059669;font-weight:700;">Prossimo: ${escapeHtml(s.nextDepartures[0].routeCode)} alle ${escapeHtml(s.nextDepartures[0].departureTime)}</span>`
      : '';

    L.marker([s.latitude, s.longitude], { icon: stopIcon })
      .bindPopup(`
        <div style="font-size:12px;">
          <strong>${escapeHtml(s.name)}</strong> (${escapeHtml(s.type)})<br/>
          Distanza: <strong>${s.distanceMeters} m</strong> (~${s.walkingMinutes} min a piedi)
          ${nextBusInfo}
        </div>
      `)
      .addTo(state.nearbyMarkersLayer);
  });

  state.nearbyMap.setView([state.gps.lat, state.gps.lon], state.gps.radius <= 2000 ? 14 : 12);
}

function renderNearbyStopCards(nearbyStops) {
  const container = document.getElementById('nearby-stops-container');
  if (!container) return;

  if (!nearbyStops || nearbyStops.length === 0) {
    container.innerHTML = `
      <div class="col-span-full bg-white dark:bg-slate-900 rounded-2xl p-6 text-center border border-slate-200 dark:border-slate-800">
        <p class="text-sm font-bold text-slate-700 dark:text-slate-200">Nessuna fermata nel raggio selezionato.</p>
        <p class="text-xs text-slate-500 mt-1">Aumenta il raggio a 5 km o 10 km oppure scegli un preset nel Lazio.</p>
      </div>
    `;
    return;
  }

  container.innerHTML = nearbyStops
    .map((s) => {
      const isTpl = s.type === 'TPL';
      const badgeClass = isTpl ? 'bg-emerald-600 text-white' : 'bg-cotral-600 text-white';
      const distLabel = s.distanceMeters < 1000
        ? `${s.distanceMeters} m`
        : `${(s.distanceMeters / 1000).toFixed(2)} km`;

      const departuresHtml = s.nextDepartures && s.nextDepartures.length > 0
        ? s.nextDepartures
            .slice(0, 3)
            .map((d) => {
              const cText = formatCountdownBadgeText(d.minutesUntilDeparture);
              return `
                <div class="flex items-center justify-between py-1.5 px-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/80 text-xs">
                  <div class="flex items-center gap-2 min-w-0 pr-2">
                    <span class="px-1.5 py-0.5 rounded font-mono font-extrabold text-[10px] ${
                      d.agency.includes('TPL') ? 'bg-emerald-600 text-white' : 'bg-cotral-600 text-white'
                    }">${escapeHtml(d.routeCode)}</span>
                    <span class="font-semibold text-slate-700 dark:text-slate-200 truncate">→ ${escapeHtml(d.destinationName)}</span>
                  </div>
                  <div class="flex items-center gap-2 shrink-0">
                    <span class="font-mono font-bold text-slate-900 dark:text-white">${escapeHtml(d.departureTime)}</span>
                    <span class="px-2 py-0.5 rounded-md bg-amber-400/20 text-amber-700 dark:text-amber-300 font-extrabold text-[11px]">${cText}</span>
                  </div>
                </div>
              `;
            })
            .join('')
        : `<div class="text-xs text-slate-400 italic py-2">Nessuna partenza imminente.</div>`;

      return `
        <div class="bg-white dark:bg-slate-900 rounded-2xl shadow-sm border border-slate-200/90 dark:border-slate-800 p-4 flex flex-col justify-between gap-3">
          <div>
            <div class="flex items-start justify-between gap-2">
              <div>
                <div class="flex items-center gap-1.5">
                  <span class="px-2 py-0.5 rounded text-[10px] font-extrabold uppercase ${badgeClass}">${escapeHtml(s.type)}</span>
                  <span class="text-[11px] font-semibold text-slate-500 dark:text-slate-400">${escapeHtml(s.municipality)} • Zona ${escapeHtml(s.metrebusZone)}</span>
                </div>
                <h4 class="text-sm font-extrabold text-slate-900 dark:text-white mt-1">
                  ${escapeHtml(s.name)}
                </h4>
              </div>
              <div class="text-right shrink-0">
                <span class="inline-block px-2.5 py-1 rounded-xl bg-emerald-50 dark:bg-emerald-950/60 text-emerald-700 dark:text-emerald-300 text-xs font-extrabold">
                  ${distLabel}
                </span>
                <div class="text-[10px] text-slate-400 mt-0.5">
                  <i class="fa-solid fa-person-walking mr-1"></i>${s.walkingMinutes} min a piedi
                </div>
              </div>
            </div>

            <div class="mt-3 space-y-1.5">
              <div class="text-[10px] font-bold uppercase tracking-wider text-slate-400">
                Prossimi Transiti da ${escapeHtml(s.defaultPlatform)}:
              </div>
              ${departuresHtml}
            </div>
          </div>

          <div class="pt-2.5 border-t border-slate-100 dark:border-slate-800 flex items-center justify-between gap-2">
            <button type="button" onclick="openStopBoardModal(${s.id})"
              class="flex-1 py-2 px-3 rounded-xl bg-slate-900 dark:bg-slate-800 hover:bg-cotral-600 text-amber-300 hover:text-white text-xs font-bold flex items-center justify-center gap-1.5 transition">
              <i class="fa-solid fa-tv"></i>
              <span>Apri Palina LED</span>
            </button>
            <button type="button" onclick="selectStopAsOrigin(${s.id})"
              class="py-2 px-3 rounded-xl bg-blue-50 dark:bg-slate-800 hover:bg-cotral-600 text-cotral-600 dark:text-blue-300 hover:text-white text-xs font-bold transition">
              Parti da qui →
            </button>
          </div>
        </div>
      `;
    })
    .join('');
}

function selectStopAsOrigin(stopId) {
  const fromSelect = document.getElementById('select-from-stop');
  if (fromSelect) {
    fromSelect.value = String(stopId);
  }
  switchTab('search');
  executeTripSearch();
}

/* ==========================================
   6. GESTIONE PREFERITI E COUNTDOWN CASA-LAVORO
   ========================================== */
function loadFavoritesFromStorage() {
  try {
    const rawRoutes = localStorage.getItem(STORAGE_KEYS.FAV_ROUTES);
    const rawStops = localStorage.getItem(STORAGE_KEYS.FAV_STOPS);

    if (rawRoutes) {
      state.favoriteRoutes = JSON.parse(rawRoutes);
    } else {
      // Pre-seed con le tratte simbolo del progetto per mostrare subito il Countdown!
      state.favoriteRoutes = [
        { fromId: 5, toId: 1, label: 'Pendolare Mattina: Zagarolo FS → Roma Anagnina' },
        { fromId: 6, toId: 5, label: 'Navetta TPL: Zagarolo Centro → Stazione FS' }
      ];
      localStorage.setItem(STORAGE_KEYS.FAV_ROUTES, JSON.stringify(state.favoriteRoutes));
    }

    if (rawStops) {
      state.favoriteStops = JSON.parse(rawStops);
    } else {
      state.favoriteStops = [5, 1, 9, 6];
      localStorage.setItem(STORAGE_KEYS.FAV_STOPS, JSON.stringify(state.favoriteStops));
    }
  } catch {
    state.favoriteRoutes = [{ fromId: 5, toId: 1, label: 'Zagarolo FS → Roma Anagnina' }];
    state.favoriteStops = [5, 1];
  }

  updateFavoriteBadges();

  document.getElementById('btn-refresh-favorites')?.addEventListener('click', () => {
    renderFavoritesSection();
    showToast('Countdown preferiti aggiornati!');
  });
}

function updateFavoriteBadges() {
  const count = state.favoriteRoutes.length;
  const dBadge = document.getElementById('desktop-fav-badge');
  const mBadge = document.getElementById('mobile-fav-badge');
  if (dBadge) dBadge.textContent = String(count);
  if (mBadge) mBadge.textContent = String(count);
}

function toggleFavoriteRoute(fromId, toId) {
  const existingIdx = state.favoriteRoutes.findIndex(
    (r) => r.fromId === fromId && r.toId === toId
  );

  if (existingIdx >= 0) {
    state.favoriteRoutes.splice(existingIdx, 1);
    showToast('Tratta rimossa dai Preferiti');
  } else {
    const fStop = state.allStops.find((s) => s.id === fromId);
    const tStop = state.allStops.find((s) => s.id === toId);
    const label = `${fStop?.municipality || 'Partenza'} → ${tStop?.municipality || 'Arrivo'}`;
    state.favoriteRoutes.unshift({ fromId, toId, label });
    showToast('★ Tratta salvata nei Preferiti con Countdown!');
  }

  localStorage.setItem(STORAGE_KEYS.FAV_ROUTES, JSON.stringify(state.favoriteRoutes));
  updateFavoriteBadges();
}

async function renderFavoritesSection() {
  const routesContainer = document.getElementById('favorites-routes-container');
  const stopsContainer = document.getElementById('favorites-stops-container');
  if (!routesContainer || !stopsContainer) return;

  if (state.favoriteRoutes.length === 0) {
    routesContainer.innerHTML = `
      <div class="p-6 text-center rounded-2xl bg-slate-50 dark:bg-slate-800/50 text-xs text-slate-500">
        Nessuna tratta preferita salvata. Usa il pulsante <strong>"Salva Tratta"</strong> nella scheda Cerca!
      </div>
    `;
  } else {
    const timeParam = getEffectiveTimeStr();
    const cardsHtml = await Promise.all(
      state.favoriteRoutes.map(async (fav, idx) => {
        const res = await fetch(
          `/api/trips/search?from=${fav.fromId}&to=${fav.toId}&time=${encodeURIComponent(timeParam)}`
        );
        const sols = await res.json();
        const nextSol = sols && sols.length > 0 ? sols[0] : null;
        const secondSol = sols && sols.length > 1 ? sols[1] : null;

        const fStop = state.allStops.find((s) => s.id === fav.fromId);
        const tStop = state.allStops.find((s) => s.id === fav.toId);

        if (!nextSol) {
          return `
            <div class="p-4 rounded-2xl bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 flex items-center justify-between">
              <div>
                <h4 class="text-sm font-extrabold">${escapeHtml(fStop?.name || '')} → ${escapeHtml(tStop?.name || '')}</h4>
                <p class="text-xs text-slate-500">Nessuna corsa imminente in questa fascia</p>
              </div>
              <button type="button" onclick="removeFavoriteRouteAtIndex(${idx})" class="text-slate-400 hover:text-red-500 p-2">
                <i class="fa-solid fa-trash"></i>
              </button>
            </div>
          `;
        }

        const cText = formatCountdownBadgeText(nextSol.minutesUntilDeparture);
        const followingText = secondSol
          ? `Successiva alle ${escapeHtml(secondSol.departureTime)} (${formatCountdownBadgeText(secondSol.minutesUntilDeparture)})`
          : 'Unica soluzione nella fascia corrente';

        return `
          <div class="p-4 rounded-2xl bg-gradient-to-br from-slate-900 via-cotral-900 to-slate-900 text-white shadow-md border border-slate-700 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div class="space-y-1">
              <div class="flex items-center gap-2">
                <span class="px-2 py-0.5 rounded bg-amber-400 text-slate-950 text-[10px] font-extrabold uppercase">
                  <i class="fa-solid fa-star mr-1"></i>TRATTA PENDOLARE
                </span>
                <span class="text-xs text-blue-200 font-mono">${escapeHtml(nextSol.summaryTitle)}</span>
              </div>
              <h4 class="text-base font-extrabold">
                ${escapeHtml(fStop?.name || nextSol.departureStopName)} → ${escapeHtml(tStop?.name || nextSol.arrivalStopName)}
              </h4>
              <div class="text-xs text-blue-100/90 flex flex-wrap items-center gap-3">
                <span><i class="fa-regular fa-clock mr-1"></i>Partenza: <strong>${escapeHtml(nextSol.departureTime)}</strong> (Arrivo ${escapeHtml(nextSol.arrivalTime)})</span>
                <span>• ${escapeHtml(nextSol.realtimeStatus)}</span>
              </div>
              <div class="text-[11px] text-emerald-300 font-medium">${followingText}</div>
            </div>

            <div class="flex sm:flex-col items-center sm:items-end justify-between gap-2 shrink-0 border-t sm:border-t-0 border-white/10 pt-2.5 sm:pt-0">
              <div class="text-right">
                <div class="text-[10px] uppercase tracking-wider text-blue-200 font-bold">COUNTDOWN PARTENZA</div>
                <div class="text-2xl font-extrabold font-mono text-amber-300">${cText}</div>
              </div>
              <div class="flex items-center gap-1.5">
                <button type="button" onclick="jumpToRouteSearch(${fav.toId}, ${fav.fromId})"
                  class="px-2.5 py-1.5 rounded-lg bg-white/15 hover:bg-white/25 text-xs font-bold transition"
                  title="Cerca il viaggio di ritorno">
                  <i class="fa-solid fa-right-left mr-1"></i>Inverti Ritorno
                </button>
                <button type="button" onclick="jumpToRouteSearch(${fav.fromId}, ${fav.toId})"
                  class="px-2.5 py-1.5 rounded-lg bg-cotral-500 hover:bg-cotral-600 text-xs font-bold transition">
                  Vedi Tutte
                </button>
                <button type="button" onclick="removeFavoriteRouteAtIndex(${idx})"
                  class="px-2 py-1.5 rounded-lg bg-red-500/20 hover:bg-red-500/40 text-red-300 text-xs transition"
                  title="Rimuovi dai preferiti">
                  <i class="fa-solid fa-trash"></i>
                </button>
              </div>
            </div>
          </div>
        `;
      })
    );

    routesContainer.innerHTML = cardsHtml.join('');
  }

  // Render Favorite Stops (Paline)
  const favStopsObjs = state.favoriteStops
    .map((id) => state.allStops.find((s) => s.id === id))
    .filter(Boolean);

  stopsContainer.innerHTML = favStopsObjs
    .map(
      (s) => `
      <div class="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/90 border border-slate-200 dark:border-slate-700 flex items-center justify-between gap-2">
        <div class="min-w-0">
          <span class="px-1.5 py-0.2 rounded text-[10px] font-extrabold ${
            s.type === 'TPL' ? 'bg-emerald-600 text-white' : 'bg-cotral-600 text-white'
          }">${escapeHtml(s.type)}</span>
          <h5 class="text-xs font-extrabold text-slate-800 dark:text-white truncate mt-0.5">${escapeHtml(s.name)}</h5>
          <p class="text-[11px] text-slate-500">${escapeHtml(s.defaultPlatform)} • Zona ${escapeHtml(s.metrebusZone)}</p>
        </div>
        <button type="button" onclick="openStopBoardModal(${s.id})"
          class="px-3 py-2 rounded-xl bg-slate-900 text-amber-300 hover:bg-cotral-600 hover:text-white text-xs font-bold shrink-0 flex items-center gap-1.5 transition">
          <i class="fa-solid fa-tv"></i> Palina
        </button>
      </div>
    `
    )
    .join('');
}

window.removeFavoriteRouteAtIndex = function (idx) {
  state.favoriteRoutes.splice(idx, 1);
  localStorage.setItem(STORAGE_KEYS.FAV_ROUTES, JSON.stringify(state.favoriteRoutes));
  updateFavoriteBadges();
  renderFavoritesSection();
  showToast('Tratta rimossa dai preferiti');
};

window.jumpToRouteSearch = function (fromId, toId) {
  const fromSelect = document.getElementById('select-from-stop');
  const toSelect = document.getElementById('select-to-stop');
  if (fromSelect && toSelect) {
    fromSelect.value = String(fromId);
    toSelect.value = String(toId);
  }
  switchTab('search');
  executeTripSearch();
};

/* ==========================================
   7. MODALI: PALINA ELETTRONICA LED & MAPPA TRATTA
   ========================================== */
function bindModalEvents() {
  document.getElementById('btn-close-board-modal')?.addEventListener('click', () => {
    document.getElementById('modal-stop-board')?.classList.add('hidden');
  });

  document.getElementById('btn-close-detail-modal')?.addEventListener('click', () => {
    document.getElementById('modal-trip-detail')?.classList.add('hidden');
  });

  document.getElementById('btn-board-use-as-origin')?.addEventListener('click', () => {
    if (state.activeBoardStopId) {
      document.getElementById('modal-stop-board')?.classList.add('hidden');
      selectStopAsOrigin(state.activeBoardStopId);
    }
  });

  document.getElementById('btn-board-toggle-fav-stop')?.addEventListener('click', () => {
    if (!state.activeBoardStopId) return;
    const idx = state.favoriteStops.indexOf(state.activeBoardStopId);
    if (idx >= 0) {
      state.favoriteStops.splice(idx, 1);
      showToast('Palina rimossa dai preferiti');
    } else {
      state.favoriteStops.push(state.activeBoardStopId);
      showToast('★ Palina aggiunta alle Fermate Preferite!');
    }
    localStorage.setItem(STORAGE_KEYS.FAV_STOPS, JSON.stringify(state.favoriteStops));
  });
}

window.openStopBoardModal = async function (stopId) {
  state.activeBoardStopId = stopId;
  const modal = document.getElementById('modal-stop-board');
  const listEl = document.getElementById('board-departures-list');
  if (!modal || !listEl) return;

  modal.classList.remove('hidden');
  listEl.innerHTML = `<div class="text-center py-6 text-amber-300 font-mono text-xs">SINCRONIZZAZIONE TELEINDICATORE IN CORSO...</div>`;

  try {
    const timeParam = getEffectiveTimeStr();
    const res = await fetch(`/api/stops/${stopId}/board?time=${encodeURIComponent(timeParam)}`);
    const data = await res.json();

    document.getElementById('board-stop-name').textContent = data.stop.name;
    document.getElementById('board-stop-type-badge').textContent = data.stop.type;
    document.getElementById('board-stop-zone').textContent = `Zona Metrebus ${data.stop.metrebusZone} • ${data.stop.defaultPlatform}`;
    document.getElementById('board-ref-time').textContent = `ORA: ${data.referenceTime}`;

    if (!data.departures || data.departures.length === 0) {
      listEl.innerHTML = `<div class="led-board-bg p-4 rounded-xl text-center led-text-amber text-xs">NESSUNA CORSA IN PARTENZA</div>`;
      return;
    }

    listEl.innerHTML = data.departures
      .map((d) => {
        const waitStr = d.minutesUntilDeparture <= 1
          ? 'IN ARRIVO'
          : `${d.minutesUntilDeparture} MIN`;

        return `
          <div class="led-board-bg rounded-xl p-3 flex items-center justify-between gap-2">
            <div class="min-w-0">
              <div class="flex items-center gap-2">
                <span class="px-1.5 py-0.5 rounded text-[10px] font-mono font-bold ${
                  d.agency.includes('TPL') ? 'bg-emerald-700 text-emerald-100' : 'bg-cotral-600 text-white'
                }">${escapeHtml(d.routeCode)}</span>
                <span class="led-text-amber font-bold text-xs sm:text-sm truncate">${escapeHtml(d.destinationName)}</span>
              </div>
              <div class="text-[11px] text-slate-400 mt-1 flex flex-wrap items-center gap-2">
                <span>${escapeHtml(d.platform)}</span>
                <span>• ${escapeHtml(d.busModel)} (${escapeHtml(d.fleetNumber)})</span>
                <span>• ${escapeHtml(d.price)}</span>
              </div>
            </div>
            <div class="text-right shrink-0">
              <div class="led-text-green font-extrabold text-sm sm:text-base">${waitStr}</div>
              <div class="text-[11px] text-slate-400 font-mono">Prog. ${escapeHtml(d.departureTime)}</div>
            </div>
          </div>
        `;
      })
      .join('');
  } catch (err) {
    console.error('Errore apertura palina:', err);
  }
};

window.openTripDetailModal = function (solutionId) {
  const sol = state.currentSolutions.find((s) => s.solutionId === solutionId);
  const modal = document.getElementById('modal-trip-detail');
  const legsEl = document.getElementById('detail-modal-legs');
  if (!sol || !modal || !legsEl) return;

  document.getElementById('detail-modal-title').textContent = `${sol.departureStopName} → ${sol.arrivalStopName}`;
  document.getElementById('detail-modal-badge').textContent = `${sol.summaryTitle} • Durata Totale ${sol.totalDurationMinutes} min • Tariffa ${sol.totalPrice}`;

  legsEl.innerHTML = sol.legs
    .map(
      (leg, idx) => `
      <div class="p-3.5 rounded-2xl bg-slate-50 dark:bg-slate-800 border border-slate-200 dark:border-slate-700 space-y-2">
        <div class="flex items-center justify-between">
          <span class="px-2.5 py-0.5 rounded text-xs font-extrabold text-white" style="background:${leg.colorHex}">
            Tratta ${idx + 1}: ${escapeHtml(leg.agency)} • Linea ${escapeHtml(leg.routeCode)}
          </span>
          <span class="text-xs font-bold text-emerald-600 dark:text-emerald-400">${escapeHtml(leg.price)} (Tap&amp;Go)</span>
        </div>
        <div class="text-xs font-semibold text-slate-600 dark:text-slate-300">${escapeHtml(leg.routeDescription)}</div>
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-2 pt-1 text-xs">
          <div class="p-2.5 rounded-xl bg-white dark:bg-slate-900 border border-slate-200/70 dark:border-slate-700">
            <div class="text-[10px] font-bold uppercase text-slate-400">PARTENZA (${escapeHtml(leg.departureTime)})</div>
            <div class="font-bold text-slate-900 dark:text-white mt-0.5">${escapeHtml(leg.departureStopName)}</div>
            <div class="text-[11px] text-cotral-600 dark:text-blue-400">${escapeHtml(leg.platform)}</div>
          </div>
          <div class="p-2.5 rounded-xl bg-white dark:bg-slate-900 border border-slate-200/70 dark:border-slate-700">
            <div class="text-[10px] font-bold uppercase text-slate-400">ARRIVO (${escapeHtml(leg.arrivalTime)})</div>
            <div class="font-bold text-slate-900 dark:text-white mt-0.5">${escapeHtml(leg.arrivalStopName)}</div>
            <div class="text-[11px] text-slate-500">Durata tratta: ${leg.durationMinutes} min</div>
          </div>
        </div>
        <div class="text-[11px] text-slate-500 flex flex-wrap items-center justify-between pt-1">
          <span>Mezzo: <strong>${escapeHtml(leg.busModel)} ${escapeHtml(leg.fleetNumber)}</strong></span>
          <span>Percorso: <strong>${escapeHtml(leg.viaNotes)}</strong></span>
        </div>
      </div>
    `
    )
    .join('');

  modal.classList.remove('hidden');

  // Renderizza la mappa del tragitto
  setTimeout(() => {
    if (typeof L === 'undefined') return;
    if (!state.detailMap) {
      state.detailMap = L.map('modal-trip-map');
      L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 18,
        attribution: '&copy; OpenStreetMap'
      }).addTo(state.detailMap);
    }

    state.detailMap.eachLayer((layer) => {
      if (!(layer instanceof L.TileLayer)) {
        state.detailMap.removeLayer(layer);
      }
    });

    const coords = [];
    sol.legs.forEach((leg) => {
      const p1 = [leg.departureLat, leg.departureLon];
      const p2 = [leg.arrivalLat, leg.arrivalLon];
      coords.push(p1, p2);

      L.marker(p1)
        .bindPopup(`<strong>Partenza: ${escapeHtml(leg.departureStopName)}</strong> (${escapeHtml(leg.departureTime)})`)
        .addTo(state.detailMap);

      L.marker(p2)
        .bindPopup(`<strong>Arrivo: ${escapeHtml(leg.arrivalStopName)}</strong> (${escapeHtml(leg.arrivalTime)})`)
        .addTo(state.detailMap);

      L.polyline([p1, p2], {
        color: leg.colorHex || '#003399',
        weight: 5,
        opacity: 0.85
      }).addTo(state.detailMap);
    });

    state.detailMap.invalidateSize();
    if (coords.length > 0) {
      state.detailMap.fitBounds(coords, { padding: [30, 30] });
    }
  }, 150);
};

/* ==========================================
   8. STATO DELLA RETE, HUB E INFOMOBILITÀ
   ========================================== */
async function loadNetworkStatusAndAlerts() {
  const hubsContainer = document.getElementById('hubs-status-container');
  const alertsContainer = document.getElementById('alerts-list-container');
  const overallBadge = document.getElementById('network-overall-badge');

  try {
    const timeParam = getEffectiveTimeStr();
    const res = await fetch(`/api/network/status?time=${encodeURIComponent(timeParam)}`);
    const data = await res.json();

    if (overallBadge) {
      overallBadge.textContent = data.overallStatus;
    }

    if (hubsContainer && data.hubs) {
      hubsContainer.innerHTML = data.hubs
        .map(
          (h) => `
          <div class="p-3.5 rounded-2xl bg-slate-50 dark:bg-slate-800/90 border border-slate-200 dark:border-slate-700 space-y-1.5">
            <div class="flex items-center justify-between gap-2">
              <span class="px-2 py-0.5 rounded bg-cotral-600 text-white text-[10px] font-extrabold font-mono">${escapeHtml(h.code)}</span>
              <span class="text-[11px] font-bold text-emerald-600 dark:text-emerald-400">
                <i class="fa-solid fa-circle-check mr-1"></i>${escapeHtml(h.status)}
              </span>
            </div>
            <h4 class="text-sm font-extrabold text-slate-900 dark:text-white">${escapeHtml(h.name)}</h4>
            <div class="text-xs text-slate-600 dark:text-slate-300 space-y-0.5">
              <div><i class="fa-solid fa-signs-post text-cotral-600 mr-1.5"></i><strong>Banchine:</strong> ${escapeHtml(h.activePlatforms)}</div>
              <div><i class="fa-solid fa-wifi rotate-90 text-emerald-600 mr-1.5"></i><strong>Tap&amp;Go:</strong> ${escapeHtml(h.tapAndGoStatus)} • <strong>Affluenza:</strong> ${escapeHtml(h.crowdLevel)}</div>
            </div>
            <p class="text-[11px] text-slate-500 dark:text-slate-400 pt-1 border-t border-slate-200/60 dark:border-slate-700">${escapeHtml(h.notes)}</p>
          </div>
        `
        )
        .join('');
    }

    if (alertsContainer && data.alerts) {
      alertsContainer.innerHTML = data.alerts
        .map((a) => {
          const isWarn = a.severity === 'warning';
          const isSuccess = a.severity === 'success';
          const borderClass = isWarn
            ? 'border-l-4 border-l-amber-500 bg-amber-50/50 dark:bg-amber-950/20'
            : isSuccess
            ? 'border-l-4 border-l-emerald-500 bg-emerald-50/50 dark:bg-emerald-950/20'
            : 'border-l-4 border-l-cotral-600 bg-blue-50/40 dark:bg-slate-800/70';

          return `
            <div class="p-4 rounded-2xl border border-slate-200 dark:border-slate-800 ${borderClass} space-y-1.5">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="flex items-center gap-2">
                  <span class="px-2 py-0.5 rounded text-[10px] font-extrabold uppercase bg-slate-900 text-white dark:bg-slate-700">
                    ${escapeHtml(a.category)}
                  </span>
                  <span class="text-xs font-bold text-cotral-600 dark:text-blue-300">
                    ${escapeHtml(a.affectedCorridor)} (${escapeHtml(a.affectedRouteCode)})
                  </span>
                </div>
                <span class="text-[11px] text-slate-400 font-medium">${escapeHtml(a.updatedAtText)}</span>
              </div>
              <h4 class="text-sm font-extrabold text-slate-900 dark:text-white">${escapeHtml(a.title)}</h4>
              <p class="text-xs text-slate-600 dark:text-slate-300 leading-relaxed">${escapeHtml(a.description)}</p>
            </div>
          `;
        })
        .join('');
    }
  } catch (err) {
    console.error('Errore stato rete:', err);
  }
}

function renderRoutesDirectory() {
  const container = document.getElementById('routes-directory-container');
  if (!container || !state.allRoutes) return;

  container.innerHTML = state.allRoutes
    .map((r) => {
      const isTpl = r.agency.toLowerCase().includes('tpl');
      return `
        <div class="p-3 rounded-xl bg-slate-50 dark:bg-slate-800/70 border border-slate-200 dark:border-slate-700 flex items-start gap-2.5">
          <span class="px-2 py-1 rounded-lg text-[11px] font-mono font-extrabold text-white shrink-0" style="background:${r.colorHex}">
            ${escapeHtml(r.code)}
          </span>
          <div class="min-w-0">
            <div class="text-[10px] font-bold uppercase ${isTpl ? 'text-emerald-600 dark:text-emerald-400' : 'text-cotral-600 dark:text-blue-400'}">
              ${escapeHtml(r.agency)} • ${escapeHtml(r.corridor)}
            </div>
            <div class="text-xs font-bold text-slate-800 dark:text-slate-100 mt-0.5">${escapeHtml(r.description)}</div>
          </div>
        </div>
      `;
    })
    .join('');
}

/* ==========================================
   9. UTILITIES
   ========================================== */
function formatCountdownBadgeText(mins) {
  if (mins <= 0) return 'In Banchina Ora';
  if (mins < 60) return `tra ${mins} min`;
  const h = Math.floor(mins / 60);
  const m = mins % 60;
  return m > 0 ? `tra ${h}h ${m}m` : `tra ${h}h`;
}

function showToast(msg) {
  const toast = document.getElementById('toast-notification');
  const text = document.getElementById('toast-message');
  if (!toast || !text) return;

  text.textContent = msg;
  toast.classList.remove('hidden');
  clearTimeout(window.__toastTimer);
  window.__toastTimer = setTimeout(() => {
    toast.classList.add('hidden');
  }, 2800);
}

function escapeHtml(str) {
  if (str === null || str === undefined) return '';
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

