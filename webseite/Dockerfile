FROM nginxinc/nginx-unprivileged:1.30.6-alpine3.24 AS basis

# Bricht das Bauen ab, wenn die Versionsnummern nicht zusammenpassen.
FROM basis AS geprueft
COPY . /tmp/seite
RUN sh /tmp/seite/pruefen.sh /tmp/seite

FROM basis
COPY nginx.conf /etc/nginx/conf.d/default.conf
WORKDIR /usr/share/nginx/html
COPY --from=geprueft --chown=nginx:nginx /tmp/seite/*.html /tmp/seite/*.css /tmp/seite/*.js /tmp/seite/*.svg ./
COPY --from=geprueft --chown=nginx:nginx /tmp/seite/de ./de
COPY --from=geprueft --chown=nginx:nginx /tmp/seite/bilder ./bilder
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/ || exit 1
