import { html as m, property as D, state as U, customElement as C } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement as A } from "@umbraco-cms/backoffice/lit-element";
import { c as O } from "./client.gen-Crtm1jAh.js";
var a = /* @__PURE__ */ ((t) => (t.NOT_FOUND = "NotFound", t.UNKNOWN = "Unknown", t.PREPARING = "Preparing", t.ERRORED = "Errored", t.READY = "Ready", t))(a || {});
class L {
  static getStatus(e) {
    return ((e == null ? void 0 : e.client) ?? O).get({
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
var M = Object.defineProperty, S = Object.getOwnPropertyDescriptor, W = (t) => {
  throw TypeError(t);
}, p = (t, e, s, r) => {
  for (var n = r > 1 ? void 0 : r ? S(e, s) : e, o = t.length - 1, v; o >= 0; o--)
    (v = t[o]) && (n = (r ? v(e, s, n) : v(n)) || n);
  return r && n && M(e, s, n), n;
}, k = (t, e, s) => e.has(t) || W("Cannot " + s), i = (t, e, s) => (k(t, e, "read from private field"), s ? s.call(t) : e.get(t)), l = (t, e, s) => e.has(t) ? W("Cannot add the same private member more than once") : e instanceof WeakSet ? e.add(t) : e.set(t, s), d = (t, e, s, r) => (k(t, e, "write to private field"), e.set(t, s), s), f = (t, e, s) => (k(t, e, "access private method"), s), b, u, _, E, c, R, N, y, I, g, P, w;
let h = class extends A {
  constructor() {
    super(...arguments), l(this, c), this._value = null, this._status = null, this._statusLoading = !1, this._resolved = null, l(this, b), l(this, u), l(this, _, 5e3), l(this, E, 0), l(this, N, () => {
      document.hidden ? f(this, c, R).call(this) : f(this, c, I).call(this) && i(this, g).call(this);
    }), l(this, y, () => {
      f(this, c, R).call(this), d(this, _, 5e3), d(this, E, Date.now() + 15 * 6e4), i(this, g).call(this);
    }), l(this, g, async () => {
      var r, n;
      const t = (r = this.value) == null ? void 0 : r.VideoId, e = (n = this.value) == null ? void 0 : n.JobId;
      if (!t && !e || !this.isConnected || document.hidden || i(this, u) || Date.now() >= i(this, E)) return;
      const s = d(this, u, new AbortController());
      this._statusLoading = !0;
      try {
        if (e) {
          const { data: o, response: v } = await O.get({
            security: [{ type: "http", scheme: "bearer" }],
            url: "/umbraco/ubun/api/v1/sync/" + encodeURIComponent(e),
            signal: s.signal
          });
          if (s.signal.aborted) return;
          v.status === 204 ? this._status = a.PREPARING : o ? o.failed ? this._status = a.ERRORED : (this._resolved = { VideoId: o.assetId, HlsUrl: o.playbackUrl }, this._status = a.READY) : this._status = a.UNKNOWN;
        } else {
          const { data: o } = await L.getStatus({ query: { videoId: t }, signal: s.signal });
          s.signal.aborted || (this._status = o ?? a.UNKNOWN);
        }
      } catch {
        s.signal.aborted || (this._status = a.UNKNOWN);
      } finally {
        i(this, u) === s && (d(this, u, void 0), this._statusLoading = !1, f(this, c, I).call(this) && (d(this, b, window.setTimeout(i(this, g), i(this, _))), d(this, _, Math.min(i(this, _) * 2, 3e4))));
      }
    }), l(this, P, (t) => {
      switch (t) {
        case a.PREPARING:
          return "warning";
        case a.ERRORED:
          return "danger";
        case a.READY:
          return "positive";
        default:
          return "default";
      }
    }), l(this, w, (t) => {
      switch (t) {
        case a.PREPARING:
          return "Preparing";
        case a.ERRORED:
          return "Errored";
        case a.READY:
          return "Ready";
        case a.NOT_FOUND:
          return "Not Found";
        default:
          return "Unknown";
      }
    });
  }
  set value(t) {
    var s, r;
    const e = ((s = this._value) == null ? void 0 : s.JobId) !== (t == null ? void 0 : t.JobId) || ((r = this._value) == null ? void 0 : r.VideoId) !== (t == null ? void 0 : t.VideoId);
    this._value = t, e && (this._resolved = null, this._status = null, i(this, y).call(this));
  }
  get value() {
    return this._value;
  }
  connectedCallback() {
    super.connectedCallback(), document.addEventListener("visibilitychange", i(this, N)), i(this, y).call(this);
  }
  disconnectedCallback() {
    document.removeEventListener("visibilitychange", i(this, N)), f(this, c, R).call(this), super.disconnectedCallback();
  }
  render() {
    const t = this._resolved ?? this.value;
    return t ? m`<uui-ref-node name=${t.VideoId ?? "No asset id"} detail=${t.HlsUrl ?? "No playback URL"} readonly>
          <uui-icon slot="icon" name="icon-video"></uui-icon>
          ${this._statusLoading ? m`<uui-loader size="s" slot="tag"></uui-loader>` : m`<uui-tag size="s" slot="tag" color=${i(this, P).call(this, this._status)} @click=${i(this, y)}>${i(this, w).call(this, this._status)}</uui-tag>`}
        </uui-ref-node>` : m`<uui-tag look="placeholder">No video uploaded to Bunny Stream</uui-tag>`;
  }
};
b = /* @__PURE__ */ new WeakMap();
u = /* @__PURE__ */ new WeakMap();
_ = /* @__PURE__ */ new WeakMap();
E = /* @__PURE__ */ new WeakMap();
c = /* @__PURE__ */ new WeakSet();
R = function() {
  var t;
  window.clearTimeout(i(this, b)), (t = i(this, u)) == null || t.abort(), d(this, u, void 0), this._statusLoading = !1;
};
N = /* @__PURE__ */ new WeakMap();
y = /* @__PURE__ */ new WeakMap();
I = function() {
  return this._status === null || this._status === a.UNKNOWN || this._status === a.PREPARING;
};
g = /* @__PURE__ */ new WeakMap();
P = /* @__PURE__ */ new WeakMap();
w = /* @__PURE__ */ new WeakMap();
p([
  D()
], h.prototype, "value", 1);
p([
  U()
], h.prototype, "_value", 2);
p([
  U()
], h.prototype, "_status", 2);
p([
  U()
], h.prototype, "_statusLoading", 2);
p([
  U()
], h.prototype, "_resolved", 2);
h = p([
  C("ubun-property-editor-ui-bunny-stream-sync")
], h);
const K = h;
export {
  h as UBunPropertyEditorUIBunnyStreamSyncElement,
  K as default
};
//# sourceMappingURL=property-editor-ui-bunny-stream-sync.element-DzaxSi7E.js.map
