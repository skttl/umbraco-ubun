import { html, customElement, property, state } from '@umbraco-cms/backoffice/external/lit';
import type {
  UmbPropertyEditorUiElement,
} from '@umbraco-cms/backoffice/property-editor';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { BunnyStreamValue } from './types/bunnystreamvalue';
import { VideoStatus, Ubun } from './api';

@customElement('ubun-property-editor-ui-bunny-stream-sync')
export class UBunPropertyEditorUIBunnyStreamSyncElement extends UmbLitElement implements UmbPropertyEditorUiElement {

  @property()
  public set value(newValue: BunnyStreamValue | undefined | null) {
    this._value = newValue;
    this.#fetchStatus();
  }
  public get value(): BunnyStreamValue | undefined | null {
    return this._value;
  }

  @state()
  private _value: BunnyStreamValue | undefined | null = null;

  @state()
  private _status: VideoStatus | null = null;

  @state()
  private _statusLoading = false;


  #fetchStatus = async () => {
    if (!this.value?.VideoId) {
      this._status = null;
      return;
    }
    this._statusLoading = true;

    const { data } = await Ubun.getStatus({ query: { videoId: this.value.VideoId } });

    this._statusLoading = false;
    this._status = data as unknown as VideoStatus;

    if (this._status === VideoStatus.UNKNOWN || this._status === VideoStatus.PREPARING) {
      setTimeout(() => this.#fetchStatus(), 5000);
    }
  }

  #assetStatusColor = (status: VideoStatus | null) => {
    switch (status) {
      case VideoStatus.PREPARING:
        return 'warning';
      case VideoStatus.ERRORED:
        return 'danger';
      case VideoStatus.READY:
        return 'positive';
      case VideoStatus.NOT_FOUND:
      case VideoStatus.UNKNOWN:
      default:
        return 'default';
    }
  }

  #assetStatusLabel = (status: VideoStatus | null) => {
    switch (status) {
      case VideoStatus.PREPARING:
        return 'Preparing';
      case VideoStatus.ERRORED:
        return 'Errored';
      case VideoStatus.READY:
        return 'Ready';
      case VideoStatus.NOT_FOUND:
        return 'Not Found';
      case VideoStatus.UNKNOWN:
      default:
        return 'Unknown';
    }
  }

  override render() {
    return this.value
      ? html`
          <uui-ref-node name=${this.value?.VideoId ?? "No video id"} detail=${this.value?.HlsUrl ?? "No HLS URL"} readonly>
            <uui-icon slot="icon" name="icon-video"></uui-icon>
            ${this._statusLoading
              ? html`<uui-loader size="s" slot="tag"></uui-loader>`
              : html`<uui-tag size="s" slot="tag" color=${this.#assetStatusColor(this._status)} @click=${this.#fetchStatus}>${this.#assetStatusLabel(this._status)}</uui-tag>`
            }

          </uui-ref-node>
        `
      : html`<uui-tag look="placeholder">No video uploaded to Bunny Stream</uui-tag>`
  }
}

export default UBunPropertyEditorUIBunnyStreamSyncElement;

declare global {
  interface HTMLElementTagNameMap {
    'ubun-property-editor-ui-bunny-stream-sync': UBunPropertyEditorUIBunnyStreamSyncElement;
  }
}
