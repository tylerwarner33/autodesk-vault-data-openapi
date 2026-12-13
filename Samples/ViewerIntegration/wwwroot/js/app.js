import { initializeViewer, loadPdf } from './viewer.js';

const vaultSelect = document.getElementById('vault-select');
const searchForm = document.getElementById('search-form');
const searchText = document.getElementById('search-text');
const searchResults = document.getElementById('search-results');
const openForm = document.getElementById('open-form');
const fileVersionIdInput = document.getElementById('file-version-id');
const statusText = document.getElementById('status');

function showStatus(message, isError = false) {
  statusText.textContent = message;
  statusText.classList.toggle('error', isError);
}

// Search still works if the viewer cannot start (ex. no WebGL), so keep the error and show it.
let viewer = null;
let viewerError = null;

try {
  viewer = await initializeViewer(document.getElementById('viewer'));
} catch (error) {
  viewerError = error;
}

// Each call of openPdf gets a number. Only the newest call shows its PDF.
let latestLoadNumber = 0;

// Each search gets a number also. Only the newest search shows its results or its error.
let latestSearchNumber = 0;

function getVaultId() {
  if (!vaultSelect.value) {
    throw new Error('Select a Knowledge Vault.');
  }

  return vaultSelect.value;
}

async function getJson(url) {
  const response = await fetch(url);

  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.detail ?? problem?.title ?? `${response.status} ${response.statusText}`);
  }

  return response.json();
}

async function loadVaults() {
  const vaults = await getJson('api/vault/vaults');

  vaultSelect.replaceChildren(...vaults.map((vault) => new Option(vault.name, vault.id)));
  vaultSelect.disabled = vaults.length === 0;

  showStatus(vaults.length === 0 ? 'No Knowledge Vaults found.' : 'Search for a PDF file.');
}

async function searchPdfFiles() {
  const vaultId = getVaultId();
  const query = encodeURIComponent(searchText.value);
  const searchNumber = ++latestSearchNumber;
  let pdfFiles;

  try {
    pdfFiles = await getJson(`api/vault/vaults/${encodeURIComponent(vaultId)}/pdf-files?query=${query}`);
  } catch (error) {
    if (searchNumber !== latestSearchNumber) {
      return;
    }

    throw error;
  }

  if (searchNumber !== latestSearchNumber) {
    return;
  }

  searchResults.replaceChildren(...pdfFiles.map((pdfFile) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = pdfFile.name;

    const details = document.createElement('small');
    details.textContent = [pdfFile.folder, pdfFile.version ? `Version ${pdfFile.version}` : null]
      .filter(Boolean)
      .join(' - ');
    button.append(details);

    button.addEventListener('click', runWithStatus(() => openPdf(vaultId, pdfFile.fileVersionId, button)));

    const item = document.createElement('li');
    item.append(button);
    return item;
  }));

  showStatus(`${pdfFiles.length} PDF file(s) found.`);
}

async function openPdf(vaultId, fileVersionId, button = null) {
  for (const current of searchResults.querySelectorAll('[aria-current]')) {
    current.removeAttribute('aria-current');
  }
  button?.setAttribute('aria-current', 'true');

  if (!viewer) {
    throw new Error(`The viewer did not start: ${viewerError?.message ?? 'unknown error'}`);
  }

  if (!fileVersionId) {
    throw new Error('Enter a file version ID.');
  }

  const loadNumber = ++latestLoadNumber;
  showStatus('Loading...');

  try {
    await showPdf(vaultId, fileVersionId, loadNumber);
  } catch (error) {
    // A newer call owns the status now, so do not show the error of this one.
    if (loadNumber === latestLoadNumber) {
      throw error;
    }
  }
}

async function showPdf(vaultId, fileVersionId, loadNumber) {
  // Check the file version first. The PDF loader of the viewer does not report an HTTP error
  // (ex. 404) to the loadModel error callback, so a missing file would otherwise fail silently.
  const pdfFile = await getJson(`api/vault/vaults/${encodeURIComponent(vaultId)}/pdf-files/${encodeURIComponent(fileVersionId)}`);

  if (loadNumber !== latestLoadNumber) {
    return;
  }

  showStatus(`Loading ${pdfFile.name}...`);
  const model = await loadPdf(viewer, vaultId, pdfFile.fileVersionId);

  // A newer call started while this PDF loaded. Remove this PDF, so that only the newest one shows.
  if (loadNumber !== latestLoadNumber) {
    viewer.unloadModel(model);
    return;
  }

  showStatus(`Showing ${pdfFile.name}.`);
}

function runWithStatus(action) {
  return (event) => {
    event?.preventDefault();
    action().catch((error) => showStatus(error.message, true));
  };
}

searchForm.addEventListener('submit', runWithStatus(searchPdfFiles));
openForm.addEventListener('submit', runWithStatus(async () => openPdf(getVaultId(), fileVersionIdInput.value.trim())));

// The results are from the vault that was selected before. Remove them, and ignore a search that still runs.
vaultSelect.addEventListener('change', () => {
  latestSearchNumber++;
  searchResults.replaceChildren();
  showStatus('Search for a PDF file.');
});

// Show the viewer error after the vaults load, so that the vault status does not hide it.
loadVaults()
  .then(() => {
    if (viewerError) {
      showStatus(`The viewer did not start: ${viewerError.message}`, true);
    }
  })
  .catch((error) => showStatus(error.message, true));
