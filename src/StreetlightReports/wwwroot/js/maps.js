// Streetlight Reports: maps (iteration 2).
//
// Leaflet (served from /lib/leaflet) draws OpenStreetMap tiles. Every map here is an extra:
// the form and the lists work without it, and nothing is only available on a map.
//
//   [data-map-picker]  "Show us on the map" on the report form
//   [data-staff-map]   the staff map of every report with a pin
//   [data-mini-map]    a small map showing one pin
//
// Text from the database (street names, landmarks) is always added with textContent, never
// innerHTML, so it can never run as HTML or script (cross-site scripting).

const L = window.L;
const kit = document.getElementById('map-kit');

// The API says "inProgress"; our CSS classes say "in-progress".
const PIN_STYLE = { received: 'received', inProgress: 'in-progress', resolved: 'resolved' };

if (L && kit) {
  document.querySelectorAll('[data-map-picker]').forEach(initPicker);
  document.querySelectorAll('[data-staff-map]').forEach(initStaffMap);
  document.querySelectorAll('[data-mini-map]').forEach(initMiniMap);
  document.querySelectorAll('[data-map-fallback]').forEach((element) => { element.hidden = true; });
}

// ---------------------------------------------------------------------------------------------
// Shared helpers
// ---------------------------------------------------------------------------------------------

function readSettings() {
  return {
    tiles: kit.dataset.tiles,
    attribution: kit.dataset.attribution,
    serviceArea: L.latLngBounds(JSON.parse(kit.dataset.serviceArea)),
    startView: L.latLngBounds(JSON.parse(kit.dataset.startView)),
  };
}

function createMap(container, settings, options = {}) {
  const map = L.map(container, {
    maxBounds: settings.serviceArea.pad(0.1),
    maxBoundsViscosity: 0.8,
    minZoom: 11,
    // Scrolling the page should never get stuck zooming a map. Use + and -, or pinch.
    scrollWheelZoom: false,
    ...options,
  });
  L.tileLayer(settings.tiles, { maxZoom: 19, attribution: settings.attribution }).addTo(map);
  return map;
}

// Every marker is the same pixel art pin; CSS chooses its colour and symbol from the class.
function pinIcon(style) {
  return L.divIcon({
    className: `map-pin map-pin--${style}`,
    html: kit.innerHTML,
    iconSize: [26, 28],
    iconAnchor: [13, 28],
    popupAnchor: [0, -24],
  });
}

// GeoJSON stores [longitude, latitude]; Leaflet wants [latitude, longitude].
function toLatLng(feature) {
  const [longitude, latitude] = feature.geometry.coordinates;
  return L.latLng(latitude, longitude);
}

async function fetchReports(status) {
  const query = status ? `?status=${encodeURIComponent(status)}` : '';
  const response = await fetch(`/api/reports.geojson${query}`, { headers: { Accept: 'application/geo+json' } });
  if (!response.ok) {
    throw new Error(`Could not load reports (${response.status})`);
  }
  return (await response.json()).features;
}

// ---------------------------------------------------------------------------------------------
// The report form: "Show us on the map"
// ---------------------------------------------------------------------------------------------

function initPicker(root) {
  const settings = readSettings();
  const find = (name) => root.querySelector(`[data-map-${name}]`);
  const canvas = find('canvas');
  const latitudeInput = find('latitude');
  const longitudeInput = find('longitude');
  const status = find('status');
  const clearButton = find('clear');
  const centreButton = find('centre');
  const suggestion = find('suggestion');
  const suggestionName = find('suggestion-name');
  const nearby = find('nearby');
  const nearbyList = find('nearby-list');
  const streetInput = document.getElementById(root.dataset.streetInput);

  // Only now that JavaScript is running does the map appear.
  root.hidden = false;
  const map = createMap(canvas, settings);
  map.fitBounds(settings.startView);

  let pin = null;
  let knownFaults = [];
  let lookupTimer;
  let lookupAbort;

  // Messages for screen reader users go into one polite live region (role="status").
  const message = { pin: '', street: '', nearby: '' };
  const announce = () => {
    status.textContent = [message.pin, message.street, message.nearby].filter(Boolean).join(' ');
  };

  function setPin(latlng, { note = 'Pin placed on the map.', zoom, silent = false } = {}) {
    if (!settings.serviceArea.contains(latlng)) {
      if (pin) {
        pin.setLatLng([Number(latitudeInput.value), Number(longitudeInput.value)]);
      }
      status.textContent = 'That spot is outside Wandsworth and Richmond, which are the only areas this service covers. The pin has not moved.';
      return;
    }

    if (pin) {
      pin.setLatLng(latlng);
    } else {
      pin = L.marker(latlng, {
        icon: pinIcon('new'), draggable: true, keyboard: false, autoPan: true, zIndexOffset: 1000,
      }).addTo(map);
      pin.on('dragend', () => setPin(pin.getLatLng(), { note: 'Pin moved.' }));
    }

    latitudeInput.value = latlng.lat.toFixed(6);
    longitudeInput.value = latlng.lng.toFixed(6);
    clearButton.hidden = false;

    if (zoom) {
      map.setView(latlng, zoom);
    } else {
      map.panTo(latlng);
    }

    message.pin = silent ? '' : note;
    message.street = '';
    showNearby(latlng);
    if (!silent) {
      announce();
    }
    suggestStreet(latlng);
  }

  function clearPin() {
    pin?.remove();
    pin = null;
    latitudeInput.value = '';
    longitudeInput.value = '';
    clearButton.hidden = true;
    suggestion.hidden = true;
    nearby.hidden = true;
    status.textContent = 'Pin removed. You can still describe where the light is in words.';
    centreButton.focus(); // the button that was focused has just been hidden
  }

  // Ask our server for the nearest street name. Waiting 700 ms means a pin being dragged
  // around does not send a request for every position it passes through.
  function suggestStreet(latlng) {
    clearTimeout(lookupTimer);
    lookupAbort?.abort();
    suggestion.hidden = true;

    lookupTimer = setTimeout(async () => {
      lookupAbort = new AbortController();
      try {
        const query = new URLSearchParams({ latitude: latlng.lat.toFixed(6), longitude: latlng.lng.toFixed(6) });
        const response = await fetch(`/api/streets/nearest?${query}`, {
          signal: lookupAbort.signal,
          headers: { Accept: 'application/json' },
        });
        if (!response.ok) {
          return;
        }
        const result = await response.json();
        const typed = streetInput?.value.trim().toLowerCase();
        suggestion.dataset.street = result.street;
        suggestionName.textContent = result.area ? `${result.street}, ${result.area}` : result.street;
        suggestion.hidden = typed === result.street.toLowerCase();
        message.street = `The nearest street is ${result.street}.`;
        announce();
      } catch {
        // The suggestion is an extra. If it fails, the resident types the street as normal.
      }
    }, 700);
  }

  // Faults already on the map within about 80 metres of the pin, so residents can see if
  // someone has beaten them to it. Fewer duplicates means less wasted work for staff.
  function showNearby(latlng) {
    const close = knownFaults
      .map((feature) => ({ properties: feature.properties, metres: latlng.distanceTo(toLatLng(feature)) }))
      .filter((fault) => fault.metres <= 80)
      .sort((a, b) => a.metres - b.metres)
      .slice(0, 3);

    nearbyList.replaceChildren(...close.map(({ properties, metres }) => {
      const item = document.createElement('li');
      const distance = metres < 10 ? 'right by your pin' : `about ${Math.round(metres / 5) * 5} metres away`;
      item.textContent = `${properties.faultTypeName} on ${properties.streetName} (${properties.landmark}), `
        + `${distance}. Status: ${properties.statusName.toLowerCase()}.`;
      return item;
    }));
    nearby.hidden = close.length === 0;
    message.nearby = close.length > 0 ? 'A fault near here has already been reported. The details are below the map.' : '';
  }

  async function showKnownFaults() {
    try {
      knownFaults = (await fetchReports()).filter((feature) => feature.properties.status !== 'resolved');
      for (const feature of knownFaults) {
        L.marker(toLatLng(feature), {
          icon: pinIcon(PIN_STYLE[feature.properties.status]), interactive: false, keyboard: false,
        }).addTo(map);
      }
      if (pin) {
        showNearby(pin.getLatLng());
      }
    } catch {
      // Without the existing faults the picker still works.
    }
  }

  // Tapping or clicking the map places the pin: a single-pointer alternative to dragging
  // (WCAG 2.5.7 Dragging Movements).
  map.on('click', (event) => setPin(event.latlng));

  // Keyboard users move the map under the crosshair, then press Enter or the button.
  canvas.addEventListener('keydown', (event) => {
    if (event.key === 'Enter' && event.target === canvas) {
      event.preventDefault();
      setPin(map.getCenter(), { note: 'Pin placed in the middle of the map.' });
    }
  });
  centreButton.addEventListener('click', () => setPin(map.getCenter(), { note: 'Pin placed in the middle of the map.' }));
  clearButton.addEventListener('click', clearPin);

  find('use-street').addEventListener('click', () => {
    if (!streetInput) {
      return;
    }
    streetInput.value = suggestion.dataset.street;
    suggestion.hidden = true;
    status.textContent = `Street name set to ${streetInput.value}.`;
    streetInput.focus();
  });

  // "Use my location": the browser asks the resident's permission first. The position is
  // only used to place the pin, and is only saved if they send the report.
  find('locate').addEventListener('click', () => {
    if (!navigator.geolocation) {
      status.textContent = 'Your browser cannot share your location. Tap the map instead.';
      return;
    }
    status.textContent = 'Finding your location…';
    navigator.geolocation.getCurrentPosition(
      (position) => {
        const here = L.latLng(position.coords.latitude, position.coords.longitude);
        if (!settings.serviceArea.contains(here)) {
          status.textContent = 'You seem to be outside Wandsworth and Richmond, so we have not used your location. Tap the map where the light is instead.';
          return;
        }
        const accuracy = Math.round(position.coords.accuracy);
        const note = accuracy > 50
          ? `Pin placed at your location. Your device says this is accurate to about ${accuracy} metres, so check the pin and move it if you need to.`
          : 'Pin placed at your location.';
        setPin(here, { note, zoom: 18 });
      },
      () => {
        status.textContent = 'We could not get your location. Tap the map where the light is, or just describe it in words above.';
      },
      { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 },
    );
  });

  // If the form came back with errors, put the pin back where it was (WCAG 3.3.7 Redundant Entry).
  if (latitudeInput.value && longitudeInput.value) {
    setPin(L.latLng(Number(latitudeInput.value), Number(longitudeInput.value)), { zoom: 17, silent: true });
  }

  showKnownFaults();
}

// ---------------------------------------------------------------------------------------------
// The staff map
// ---------------------------------------------------------------------------------------------

async function initStaffMap(root) {
  const settings = readSettings();
  const status = root.querySelector('[data-map-status]');
  root.hidden = false;
  const map = createMap(root.querySelector('[data-map-canvas]'), settings);
  map.fitBounds(settings.startView);

  try {
    const features = await fetchReports(root.dataset.status);
    const markers = features.map((feature) => {
      const p = feature.properties;
      const label = `${p.reference}: ${p.faultTypeName.toLowerCase()} on ${p.streetName}, ${p.statusName.toLowerCase()}`;
      const marker = L.marker(toLatLng(feature), { icon: pinIcon(PIN_STYLE[p.status]), title: label, riseOnHover: true })
        .bindPopup(() => popupFor(p))
        .addTo(map);
      marker.getElement()?.setAttribute('aria-label', label);
      return marker;
    });

    if (markers.length > 0) {
      map.fitBounds(L.featureGroup(markers).getBounds().pad(0.1), { maxZoom: 16 });
    }
    status.textContent = markers.length === 1
      ? 'Showing 1 report with a pin.'
      : `Showing ${markers.length} reports with a pin.`;
  } catch {
    status.textContent = 'The pins could not be loaded. The report queue has the same reports.';
  }
}

// Built from elements and textContent, so text typed by residents can never become HTML.
function popupFor(properties) {
  const popup = document.createElement('div');
  popup.className = 'map-popup';

  const link = document.createElement('a');
  link.className = 'map-popup__reference';
  link.href = `/staff/reports/${encodeURIComponent(properties.reference)}`;
  link.textContent = properties.reference;

  const street = document.createElement('p');
  street.className = 'map-popup__street';
  street.textContent = properties.streetName;

  const landmark = document.createElement('p');
  landmark.textContent = properties.landmark;

  const details = document.createElement('p');
  details.className = 'map-popup__meta';
  details.textContent = `${properties.faultTypeName} · ${properties.statusName}`;

  popup.append(link, street, landmark, details);
  return popup;
}

// ---------------------------------------------------------------------------------------------
// Mini maps (confirmation page and staff report page)
// ---------------------------------------------------------------------------------------------

function initMiniMap(root) {
  const settings = readSettings();
  const position = L.latLng(Number(root.dataset.latitude), Number(root.dataset.longitude));
  root.hidden = false;
  const map = createMap(root.querySelector('[data-map-canvas]'), settings);
  map.setView(position, 17);
  L.marker(position, { icon: pinIcon(root.dataset.pin), interactive: false, keyboard: false }).addTo(map);
}
