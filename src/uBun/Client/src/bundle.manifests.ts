import { ManifestPropertyEditorSchema, ManifestPropertyEditorUi } from '@umbraco-cms/backoffice/property-editor'

const entryPointManifest = {
  name: 'uBun Entry Point',
  type: 'backofficeEntryPoint',
  alias: 'uBun.EntryPoint',
  js: () => import('./entrypoint.js'),
}

const editorManifest: ManifestPropertyEditorUi = {
  type: 'propertyEditorUi',
  alias: 'uBun.PropertyEditorUi.BunnyStreamSync',
  name: 'Bunny Stream Sync',
  element: () => import('./property-editor-ui-bunny-stream-sync.element.js'),
  meta: {
    label: 'Bunny Stream Sync',
    icon: 'icon-video',
    group: 'media',
    propertyEditorSchemaAlias: 'uBun.Sync',

    settings: {
      properties: [
        {
          alias: "uploadPropertyAlias",
          label: "Upload Property Alias",
          description: "Set the alias of the upload property editor to sync with",
          propertyEditorUiAlias: "Umb.PropertyEditorUi.TextBox",
        },
      ],
    },
  },
};

const schemaManifest: ManifestPropertyEditorSchema = {
  type: 'propertyEditorSchema',
  name: 'Bunny Stream Sync',
  alias: 'uBun.Sync',
  meta: {
    defaultPropertyEditorUiAlias: 'uBun.PropertyEditorUi.BunnyStreamSync'
  },
};

export const manifests = [
  entryPointManifest,
  editorManifest,
  schemaManifest,
];
