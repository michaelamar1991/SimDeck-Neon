// SimDeck Neon (EN) — Local Toggle, FOV Tracker & Auto Game-Switch Helper for SimHub
// Automatically follows SimHub's selected game (DataCorePlugin.CurrentGame), updated by
// SimHub Game Switcher (-switchgame AssettoCorsa / AssettoCorsaEVO / Automobilista2).
// Tapping a top-bar tab manually previews that game until SimHub switches games again.
// Edit DEFAULT_FOV values below to match your in-game starting FOV per sim.
var SIMDECK_CONFIG = {
    DEFAULT_FOV: { AC: 30, EVO: 23, AMS2: 86 },
    FOV_MIN: 30,
    FOV_MAX: 80,
    DRIVE_MODES: ["RAIN", "ROAD", "SPORT", "RACE"],
    ARB_MIN: 1,
    ARB_MAX: 6
};

var _sdFallbackStore = null;

function _sdStore() {
    var host = (typeof globalThis !== 'undefined' && globalThis) ? globalThis : null;
    var st = host ? host["_simdeckNeon"] : _sdFallbackStore;
    if (!st) {
        st = {
            toggles: {},
            prev: {},
            fov: {
                AC: SIMDECK_CONFIG.DEFAULT_FOV.AC,
                EVO: SIMDECK_CONFIG.DEFAULT_FOV.EVO,
                AMS2: SIMDECK_CONFIG.DEFAULT_FOV.AMS2
            },
            driveModeIdx: 3,
            arbMap: 2,
            lastSimGame: '',
            manualGame: null
        };
        if (host) {
            host["_simdeckNeon"] = st;
        }
        _sdFallbackStore = st;
    }
    return st;
}

function _sdRisingRaw(fullPropName) {
    var st = _sdStore();
    var raw = $prop(fullPropName);
    var cur = (raw === 1 || raw === true || raw === "1" || (typeof raw === 'number' && raw > 0));
    var was = !!st.prev[fullPropName];
    st.prev[fullPropName] = cur;
    return cur && !was;
}

function _sdRising(inputName) {
    return _sdRisingRaw('InputStatus.GraphicalDashPlugin.SimDeck_' + inputName);
}

// Auto-follows DataCorePlugin.CurrentGame (set by SimHub Game Switcher).
// Manual tab taps override until CurrentGame changes again.
function sd_activeGame() {
    var st = _sdStore();
    var cur = '';
    try {
        cur = String($prop('DataCorePlugin.CurrentGame') || '');
    } catch (e) {
        cur = '';
    }
    var simCode = '';
    if (cur === 'AssettoCorsa') simCode = 'AC';
    else if (cur === 'AssettoCorsaEVO') simCode = 'EVO';
    else if (cur === 'Automobilista2') simCode = 'AMS2';

    // When SimHub switches to a supported game (e.g., via SimHub Game Switcher), clear any manual override
    if (simCode && simCode !== st.lastSimGame) {
        st.lastSimGame = simCode;
        st.manualGame = null;
    }

    // Optional manual override via top-bar tab buttons
    if (_sdRisingRaw('InputStatus.GraphicalDashPlugin.SimDeck_Tab_AC'))   st.manualGame = 'AC';
    if (_sdRisingRaw('InputStatus.GraphicalDashPlugin.SimDeck_Tab_EVO'))  st.manualGame = 'EVO';
    if (_sdRisingRaw('InputStatus.GraphicalDashPlugin.SimDeck_Tab_AMS2')) st.manualGame = 'AMS2';

    if (st.manualGame) return st.manualGame;
    if (simCode) return simCode;
    return 'AC';
}

function sd_isGame(gameCode) {
    return sd_activeGame() === gameCode;
}

function sd_poll(gameCode) {
    var st = _sdStore();
    // Poll toggle latches on rising edge
    var toggleIds = [];
    if (gameCode === 'AC')   toggleIds = ['AC_IGN','AC_PITLIM','AC_HAZARD','AC_LIGHTS','AC_WIPER','AC_DRS','AC_HUD'];
    if (gameCode === 'EVO')  toggleIds = ['EVO_IGN','EVO_PITLIM','EVO_HAZARD','EVO_LIGHTS','EVO_IND_L','EVO_IND_R','EVO_WIPER'];
    if (gameCode === 'AMS2') toggleIds = ['AMS2_IGN','AMS2_PITLIM','AMS2_PITREQ','AMS2_LIGHTS','AMS2_WIPER','AMS2_DRS','AMS2_ICM'];
    for (var i = 0; i < toggleIds.length; i++) {
        var id = toggleIds[i];
        if (_sdRising(id)) {
            st.toggles[id] = !st.toggles[id];
        }
    }
    // Poll FOV tracker
    if (_sdRising(gameCode + '_FOV_DN')) {
        st.fov[gameCode] = Math.max(gameCode === 'EVO' ? 10 : gameCode === 'AMS2' ? 35 : SIMDECK_CONFIG.FOV_MIN, st.fov[gameCode] - 1);
    }
    if (_sdRising(gameCode + '_FOV_UP')) {
        st.fov[gameCode] = Math.min(gameCode === 'EVO' ? 90 : gameCode === 'AMS2' ? 120 : SIMDECK_CONFIG.FOV_MAX, st.fov[gameCode] + 1);
    }
    if (_sdRising(gameCode + '_SEAT_RESET')) {
        st.fov[gameCode] = SIMDECK_CONFIG.DEFAULT_FOV[gameCode];
    }
    // Poll AC EVO drive mode & AMS2 ARB/Map local trackers
    if (gameCode === 'EVO' && _sdRising('EVO_MODE')) {
        st.driveModeIdx = (st.driveModeIdx + 1) % SIMDECK_CONFIG.DRIVE_MODES.length;
    }
    if (gameCode === 'AMS2') {
        if (_sdRising('AMS2_ARB_DN')) st.arbMap = Math.max(SIMDECK_CONFIG.ARB_MIN, st.arbMap - 1);
        if (_sdRising('AMS2_ARB_UP')) st.arbMap = Math.min(SIMDECK_CONFIG.ARB_MAX, st.arbMap + 1);
    }
    return st;
}

// Returns true if game telemetry reports active OR local latch is ON
function sd_isOn(inputId, telemValues) {
    var gameCode = inputId.indexOf('EVO_') === 0 ? 'EVO' : (inputId.indexOf('AMS2_') === 0 ? 'AMS2' : 'AC');
    var st = sd_poll(gameCode);
    if (telemValues && telemValues.length) {
        for (var i = 0; i < telemValues.length; i++) {
            var tv = telemValues[i];
            if (tv === true || tv === 1 || (typeof tv === 'number' && tv > 0)) {
                return true;
            }
        }
    }
    return !!st.toggles[inputId];
}

function sd_int(val) {
    if (val === null || val === undefined || val === '' || isNaN(Number(val))) return '—';
    return String(Math.round(Number(val)));
}

function sd_bias(val) {
    if (val === null || val === undefined || val === '' || isNaN(Number(val))) return '—';
    var n = Number(val);
    if (n > 0 && n <= 1.0) n = n * 100; // normalize 0..1 ratios
    return n.toFixed(1) + '%';
}

function sd_turbo(val) {
    if (val === null || val === undefined || val === '' || isNaN(Number(val))) return '—';
    return Number(val).toFixed(2) + 'b';
}

function sd_fovText(gameCode) {
    var st = sd_poll(gameCode);
    return String(st.fov[gameCode]) + '°';
}

function sd_fovValue(gameCode) {
    var st = sd_poll(gameCode);
    return st.fov[gameCode];
}

function sd_driveMode() {
    var st = sd_poll('EVO');
    return SIMDECK_CONFIG.DRIVE_MODES[st.driveModeIdx];
}

function sd_arbMap() {
    var st = sd_poll('AMS2');
    var telem = $prop('DataCorePlugin.GameData.NewData.EngineMap');
    if (telem !== null && telem !== undefined && telem !== '' && !isNaN(Number(telem)) && Number(telem) > 0) {
        return 'M' + Math.round(Number(telem));
    }
    return 'M' + st.arbMap;
}
