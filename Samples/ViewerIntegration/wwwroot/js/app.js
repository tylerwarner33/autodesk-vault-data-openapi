import { initializeViewer, loadPdf } from './viewer.js';

const vaultSelect = document.getElementById('vault-select');
const searchForm = document.getElementById('search-form');
const searchText = document.getElementById('search-text');
const searchResults = document.getElementById('search-results');
const openForm = document.getElementById('open-form');
const fileVersionIdInput = document.getElementById('file-version-id');
const statusText = document.getElementById('status');

const viewer = await initializeViewer(document.getElementById('viewer'));

function showStatus(message, isError = false) {
  statusText.textContent = message;
  statusText.classList.toggle('error', isError);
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
  const query = encodeURIComponent(searchText.value);
  const pdfFiles = await getJson(`api/vault/vaults/${encodeURIComponent(vaultSelect.value)}/pdf-files?query=${query}`);

  searchResults.replaceChildren(...pdfFiles.map((pdfFile) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = pdfFile.name;

    const details = document.createElement('small');
    details.textContent = [pdfFile.folder, pdfFile.version ? `Version ${pdfFile.version}` : null]
      .filter(Boolean)
      .join(' - ');
    button.append(details);

    button.addEventListener('click', runWithStatus(() => openPdf(pdfFile.fileVersionId, button)));

    const item = document.createElement('li');
    item.append(button);
    return item;
  }));

  showStatus(`${pdfFiles.length} PDF file(s) found.`);
}

async function openPdf(fileVersionId, button = null) {
  for (const current of searchResults.querySelectorAll('[aria-current]')) {
    current.removeAttribute('aria-current');
  }
  button?.setAttribute('aria-current', 'true');

  if (!fileVersionId) {
    throw new Error('Enter a file version ID.');
  }

  showStatus('Loading...');

  // Check the file version first. The PDF loader of the viewer does not report an HTTP error
  // (ex. 404) to the loadModel error callback, so a missing file would otherwise fail silently.
  const vaultId = vaultSelect.value;
  const pdfFile = await getJson(`api/vault/vaults/${encodeURIComponent(vaultId)}/pdf-files/${encodeURIComponent(fileVersionId)}`);

  showStatus(`Loading ${pdfFile.name}...`);
  await loadPdf(viewer, vaultId, pdfFile.fileVersionId);
  showStatus(`Showing ${pdfFile.name}.`);
}

function runWithStatus(action) {
  return (event) => {
    event?.preventDefault();
    action().catch((error) => showStatus(error.message, true));
  };
}

searchForm.addEventListener('submit', runWithStatus(searchPdfFiles));
openForm.addEventListener('submit', runWithStatus(() => openPdf(fileVersionIdInput.value.trim())));

runWithStatus(loadVaults)();
