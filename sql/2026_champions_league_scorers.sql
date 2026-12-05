-- Champions League Scorers feature: new tables.
-- Run this once against the Postgres database referenced by
-- DymitroApi/appsettings.json (ConnectionStrings:PostgresConnection).

CREATE TABLE IF NOT EXISTS public.footballplayers (
    id SERIAL PRIMARY KEY,
    firstname TEXT NOT NULL,
    lastname TEXT NOT NULL,
    country TEXT,
    active SMALLINT NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS public.clscorers (
    id SERIAL PRIMARY KEY,
    playerid INTEGER NOT NULL REFERENCES public.footballplayers(id),
    club TEXT NOT NULL,
    year INTEGER NOT NULL,
    goals INTEGER NOT NULL DEFAULT 0
);

CREATE INDEX IF NOT EXISTS idx_clscorers_year ON public.clscorers(year);
CREATE INDEX IF NOT EXISTS idx_clscorers_playerid ON public.clscorers(playerid);
CREATE INDEX IF NOT EXISTS idx_clscorers_club ON public.clscorers(club);
