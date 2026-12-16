-- Champions League Scorers feature: "Legend" flag for players.
-- Run this once against the Postgres database referenced by
-- DymitroApi/appsettings.json (ConnectionStrings:PostgresConnection).

ALTER TABLE public.footballplayers
    ADD COLUMN IF NOT EXISTS islegend BOOLEAN NOT NULL DEFAULT false;
