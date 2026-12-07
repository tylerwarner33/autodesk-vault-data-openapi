// Shows a PDF from Vault in the Autodesk Viewer.
//
// The viewer does not call the Vault server. It loads the PDF from the proxy endpoint of this
// application, which uses the Kiota-generated client to stream the file version content.

/**
 * Starts the viewer with the 'Autodesk.PDF' extension.
 * @param {HTMLElement} element The element that holds the viewer.
 * @returns {Promise<Autodesk.Viewing.GuiViewer3D>} The started viewer.
 */
export function initializeViewer(element) {
  return new Promise((resolve, reject) => {
    const options = {
      env: 'AutodeskProduction',
      // Do not use credentials: the proxy endpoint is on the same origin and needs no token.
      // The tutorial passes a Vault token here, but the viewer does not send it when it loads a PDF.
      useCredentials: false,
    };

    Autodesk.Viewing.Initializer(options, () => {
      const configuration = {
        // The 'Autodesk.PDF' extension adds the PDF loader to the viewer.
        extensions: ['Autodesk.PDF'],
      };

      const viewer = new Autodesk.Viewing.GuiViewer3D(element, configuration);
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
  // The URL must end with '.pdf'. The viewer selects its loader from the extension of the URL.
  const url = `api/vault/vaults/${encodeURIComponent(vaultId)}/file-versions/${encodeURIComponent(fileVersionId)}/content.pdf`;

  return new Promise((resolve, reject) => {
    if (viewer.model) {
      viewer.unloadModel(viewer.model);
    }

    viewer.loadModel(
      url,
      { page },
      (model) => resolve(model),
      (code, message) => reject(new Error(`The PDF did not load (error ${code}): ${message}`)),
    );
  });
}
