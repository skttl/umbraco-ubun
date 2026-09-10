import { html as c, property as E, state as N, customElement as R } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as f } from "@umbraco-cms/backoffice/lit-element";
import { c as g } from "./client.gen-Crtm1jAh.js";
var a = /* @__PURE__ */ ((t) => (t.NOT_FOUND = "NotFound", t.UNKNOWN = "Unknown", t.PREPARING = "Preparing", t.ERRORED = "Errored", t.READY = "Ready", t))(a || {});
class m {
  static getStatus(e) {
    return ((e == null ? void 0 : e.client) ?? g).get({
      security: [
        {
          scheme: "bearer",
          type: "http"
        }
      ],
      url: "/umbraco/ubun/api/v1/status",
      ...e
    });
  }
}
var O = Object.defineProperty, U = Object.getOwnPropertyDescriptor, y = (t) => {
  throw TypeError(t);
}, o = (t, e, s, l) => {
  for (var r = l > 1 ? void 0 : l ? U(e, s) : e, d = t.length - 1, h; d >= 0; d--)
    (h = t[d]) && (r = (l ? h(e, s, r) : h(r)) || r);
  return l && r && O(e, s, r), r;
}, P = (t, e, s) => e.has(t) || y("Cannot " + s), i = (t, e, s) => (P(t, e, "read from private field"), s ? s.call(t) : e.get(t)), _ = (t, e, s) => e.has(t) ? y("Cannot add the same private member more than once") : e instanceof WeakSet ? e.add(t) : e.set(t, s), n, p, v;
let u = class extends f {
  constructor() {
    super(...arguments), this._value = null, this._status = null, this._statusLoading = !1, _(this, n, async () => {
      var e;
      if (!((e = this.value) != null && e.VideoId)) {
        this._status = null;
        return;
      }
      this._statusLoading = !0;
      const { data: t } = await m.getStatus({ query: { videoId: this.value.VideoId } });
      this._statusLoading = !1, this._status = t, (this._status === a.UNKNOWN || this._status === a.PREPARING) && setTimeout(() => i(this, n).call(this), 5e3);
    }), _(this, p, (t) => {
      switch (t) {
        case a.PREPARING:
          return "warning";
        case a.ERRORED:
          return "danger";
        case a.READY:
          return "positive";
        case a.NOT_FOUND:
        case a.UNKNOWN:
        default:
          return "default";
      }
    }), _(this, v, (t) => {
      switch (t) {
        case a.PREPARING:
          return "Preparing";
        case a.ERRORED:
          return "Errored";
        case a.READY:
          return "Ready";
        case a.NOT_FOUND:
          return "Not Found";
        case a.UNKNOWN:
        default:
          return "Unknown";
      }
    });
  }
  set value(t) {
    this._value = t, i(this, n).call(this);
  }
  get value() {
    return this._value;
  }
  render() {
    var t, e;
    return this.value ? c`
          <uui-ref-node name=${((t = this.value) == null ? void 0 : t.VideoId) ?? "No video id"} detail=${((e = this.value) == null ? void 0 : e.HlsUrl) ?? "No HLS URL"} readonly>
            <uui-icon slot="icon" name="icon-video"></uui-icon>
            ${this._statusLoading ? c`<uui-loader size="s" slot="tag"></uui-loader>` : c`<uui-tag size="s" slot="tag" color=${i(this, p).call(this, this._status)} @click=${i(this, n)}>${i(this, v).call(this, this._status)}</uui-tag>`}

          </uui-ref-node>
        ` : c`<uui-tag look="placeholder">No video uploaded to Bunny Stream</uui-tag>`;
  }
};
n = /* @__PURE__ */ new WeakMap();
p = /* @__PURE__ */ new WeakMap();
v = /* @__PURE__ */ new WeakMap();
o([
  E()
], u.prototype, "value", 1);
o([
  N()
], u.prototype, "_value", 2);
o([
  N()
], u.prototype, "_status", 2);
o([
  N()
], u.prototype, "_statusLoading", 2);
u = o([
  R("ubun-property-editor-ui-bunny-stream-sync")
], u);
const L = u;
export {
  u as UBunPropertyEditorUIBunnyStreamSyncElement,
  L as default
};
//# sourceMappingURL=property-editor-ui-bunny-stream-sync.element-C99VxVCr.js.map
