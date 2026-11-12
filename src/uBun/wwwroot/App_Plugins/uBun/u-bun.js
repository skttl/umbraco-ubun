const t = {
  name: "uBun Entry Point",
  type: "backofficeEntryPoint",
  alias: "uBun.EntryPoint",
  js: () => import("./entrypoint-Bpw2NLaX.js")
}, e = {
  type: "propertyEditorUi",
  alias: "uBun.PropertyEditorUi.BunnyStreamSync",
  name: "Bunny Stream Sync",
  element: () => import("./property-editor-ui-bunny-stream-sync.element-C99VxVCr.js"),
  meta: {
    label: "Bunny Stream Sync",
    icon: "icon-video",
    group: "media",
    propertyEditorSchemaAlias: "uBun.Sync",
    settings: {
      properties: [
        {
          alias: "uploadPropertyAlias",
          label: "Upload Property Alias",
          description: "Set the alias of the upload property editor to sync with",
          propertyEditorUiAlias: "Umb.PropertyEditorUi.TextBox"
        }
      ]
    }
  }
}, n = {
  type: "propertyEditorSchema",
  name: "Bunny Stream Sync",
  alias: "uBun.Sync",
  meta: {
    defaultPropertyEditorUiAlias: "uBun.PropertyEditorUi.BunnyStreamSync"
  }
}, r = [
  t,
  e,
  n
];
export {
  r as manifests
};
//# sourceMappingURL=u-bun.js.map
