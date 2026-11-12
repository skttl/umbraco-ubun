import { UMB_AUTH_CONTEXT as s } from "@umbraco-cms/backoffice/auth";
import { c as o } from "./client.gen-Crtm1jAh.js";
const p = (n, r) => {
  n.consumeContext(s, async (e) => {
    const i = e == null ? void 0 : e.getOpenApiConfiguration();
    o.setConfig({
      baseUrl: (i == null ? void 0 : i.base) ?? "",
      credentials: "include"
    });
  });
};
export {
  p as onInit
};
//# sourceMappingURL=entrypoint-Bpw2NLaX.js.map
