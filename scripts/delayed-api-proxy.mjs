import http from "node:http";

const upstream = new URL(process.env.DELAY_PROXY_UPSTREAM ?? "http://127.0.0.1:5080");
const listenHost = process.env.DELAY_PROXY_HOST ?? "127.0.0.1";
const listenPort = Number(process.env.DELAY_PROXY_PORT ?? "5081");
const delayMs = Number(process.env.DELAY_PROXY_DELAY_MS ?? "2000");

if (!Number.isInteger(listenPort) || listenPort < 1 || listenPort > 65535) {
  throw new Error("DELAY_PROXY_PORT must be a valid TCP port.");
}
if (!Number.isFinite(delayMs) || delayMs < 0) {
  throw new Error("DELAY_PROXY_DELAY_MS must be zero or a positive number.");
}

const proxy = http.createServer((incoming, outgoing) => {
  const timer = setTimeout(() => {
    const request = http.request(
      {
        hostname: upstream.hostname,
        port: upstream.port || (upstream.protocol === "https:" ? 443 : 80),
        protocol: upstream.protocol,
        method: incoming.method,
        path: incoming.url,
        headers: { ...incoming.headers, host: upstream.host },
      },
      (response) => {
        outgoing.writeHead(response.statusCode ?? 502, response.headers);
        response.pipe(outgoing);
      },
    );

    request.on("error", () => {
      // Close without an HTTP response so the desktop exercises its no-response path.
      outgoing.destroy();
    });
    incoming.pipe(request);
  }, delayMs);

  outgoing.on("close", () => clearTimeout(timer));
});

proxy.listen(listenPort, listenHost, () => {
  process.stdout.write(
    "Delayed API proxy listening on http://" +
      listenHost +
      ":" +
      listenPort +
      ", forwarding to " +
      upstream +
      " after " +
      delayMs +
      " ms.\n",
  );
});
