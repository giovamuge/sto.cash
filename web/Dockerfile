# The frontend is a separate service from the API: its own image, its own
# container, its own lifecycle. They share nothing but the HTTP contract.

FROM node:22-alpine AS base

# Dependencies are installed in their own stage so a source-only change does
# not reinstall node_modules.
FROM base AS deps
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci

FROM base AS builder
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
ENV NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM base AS runner
WORKDIR /app

ENV NODE_ENV=production
ENV NEXT_TELEMETRY_DISABLED=1
ENV PORT=3000
ENV HOSTNAME=0.0.0.0

# Never root: a compromised render should not own the container.
RUN addgroup --system --gid 1001 nodejs \
	&& adduser --system --uid 1001 nextjs

# Standalone carries only the production dependencies actually reached, which
# is what keeps this image small enough to sit beside the API on a small VPS.
# Static assets and public/ are not part of it and must be copied separately.
COPY --from=builder --chown=nextjs:nodejs /app/.next/standalone ./
COPY --from=builder --chown=nextjs:nodejs /app/.next/static ./.next/static

USER nextjs
EXPOSE 3000

CMD ["node", "server.js"]
