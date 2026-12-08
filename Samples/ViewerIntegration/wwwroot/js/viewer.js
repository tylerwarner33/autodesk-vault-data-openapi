// Shows a PDF from Vault in the Autodesk Viewer.
//
// The viewer does not call the Vault server. It loads the PDF from the proxy endpoint of this
// application, which uses the Kiota-generated client to stream the file version content.
//
// Two things are necessary (see Snippets/Show-PDF-In-Viewer.md for the reasons):
// 1. The URL ends with '.pdf'.
// 2. The page calls viewer.loadModel, not Autodesk.Viewing.Document.load.

/**
 * Starts the viewer.
 * @param {HTMLElement} element The element that holds the viewer.
 * @returns {Promise<Autodesk.Viewing.GuiViewer3D>} The started viewer.
 */
export function initializeViewer(element) {
  return new Promise((resolve, reject) => {
    // No access token: the proxy endpoint is on the same origin, and the server adds the Vault token.
    Autodesk.Viewing.Initializer({ env: 'AutodeskProduction' }, () => {
      // No 'Autodesk.PDF' in the configuration: loadModel loads that extension when the URL ends with '.pdf'.
      const viewer = new Autodesk.Viewing.GuiViewer3D(element);
      const startedCode = viewer.start();

      if (startedCode > 0) {
        reject(new Error('Failed to create a viewer: WebGL is not supported.'));
        return;
      }

      resolve(viewer);
    });
  });
}

/**
 * Loads one page of a PDF file version into the viewer.
 * @param {Autodesk.Viewing.GuiViewer3D} viewer The started viewer.
 * @param {string} vaultId The ID of the Knowledge Vault.
 * @param {string} fileVersionId The ID of the PDF file version.
 * @param {number} [page=1] The page to show.
 * @returns {Promise<Autodesk.Viewing.Model>} The loaded model.
 */
export function loadPdf(viewer, vaultId, fileVersionId, page = 1) {
  // The URL must end with '.pdf'. loadModel selects its file loader from the extension of the URL path,
  // not from the Content-Type header. A URL without '.pdf' fails with error 13, "File extension not supported".
  const url = `api/vault/vaults/${encodeURIComponent(vaultId)}/file-versions/${encodeURIComponent(fileVersionId)}/content.pdf`;

  return new Promise((resolve, reject) => {
    // Remove each loaded PDF. viewer.model is set only after a load finishes, so it can miss one.
    for (const model of viewer.getAllModels()) {
      viewer.unloadModel(model);
    }

    // loadModel, not Document.load: Document.load reads a viewable manifest (bubble.json), not the bytes of a PDF.
    viewer.loadModel(
      url,
      { page },
      (model) => resolve(model),
      (code, message) => reject(new Error(`The PDF did not load (error ${code}): ${message}`)),
    );
  });
}
