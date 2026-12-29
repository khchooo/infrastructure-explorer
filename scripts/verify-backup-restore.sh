#!/usr/bin/env bash
set -euo pipefail

# Isolated synthetic PostgreSQL backup/restore verification (AC-037, NFR-05).
# Never targets production databases or real bank data.

PG_CONTAINER="${PG_CONTAINER:-infra-pg16}"
PG_USER="${PG_USER:-postgres}"
SOURCE_DB="${SOURCE_DB:-infra_explorer}"
VERIFY_DB="${VERIFY_DB:-infra_explorer_restore_verify}"
DUMP_PATH="/tmp/infra_explorer_m8_backup_verify.dump"

echo "==> [AC-037] Starting isolated backup/restore smoke test (${SOURCE_DB} -> ${VERIFY_DB})"

cleanup() {
  docker exec "${PG_CONTAINER}" rm -f "${DUMP_PATH}" >/dev/null 2>&1 || true
  docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d postgres -c "DROP DATABASE IF EXISTS ${VERIFY_DB};" >/dev/null 2>&1 || true
}
trap cleanup EXIT

docker exec "${PG_CONTAINER}" pg_dump -U "${PG_USER}" -d "${SOURCE_DB}" -Fc -f "${DUMP_PATH}"
DUMP_SIZE=$(docker exec "${PG_CONTAINER}" stat -c%s "${DUMP_PATH}")
echo "    Created custom-format backup dump (${DUMP_SIZE} bytes)."

docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d postgres -c "DROP DATABASE IF EXISTS ${VERIFY_DB};" >/dev/null
docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d postgres -c "CREATE DATABASE ${VERIFY_DB};" >/dev/null
docker exec "${PG_CONTAINER}" pg_restore -U "${PG_USER}" -d "${VERIFY_DB}" --no-owner --no-privileges "${DUMP_PATH}"

TABLES=(
  "workspaces"
  "object_types"
  "catalog_objects"
  "catalog_relationships"
  "object_reuse_grants"
  "builder_diagrams"
  "builder_releases"
  "api_contracts"
  "jira_asset_mappings"
  "jira_tech_debt_items"
  "monitoring_check_mappings"
  "audit_events"
)

for tbl in "${TABLES[@]}"; do
  SRC_CNT=$(docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d "${SOURCE_DB}" -tAc "SELECT COUNT(*) FROM ${tbl};")
  DST_CNT=$(docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d "${VERIFY_DB}" -tAc "SELECT COUNT(*) FROM ${tbl};")
  if [[ "${SRC_CNT}" != "${DST_CNT}" ]]; then
    echo "FAIL: Table ${tbl} mismatch (source=${SRC_CNT}, restored=${DST_CNT})" >&2
    exit 1
  fi
  echo "    Verified ${tbl}: ${DST_CNT} rows"
done

# Verify restored audit_events immutability trigger (AC-036 + AC-037)
if docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d "${VERIFY_DB}" -v ON_ERROR_STOP=1 -c "DELETE FROM audit_events;" >/dev/null 2>&1; then
  echo "FAIL: Restored database allowed DELETE on audit_events!" >&2
  exit 1
fi
echo "    Verified trg_audit_events_immutable trigger blocks DELETE on restored database."

# Verify restored builder_releases immutability trigger
if docker exec "${PG_CONTAINER}" psql -U "${PG_USER}" -d "${VERIFY_DB}" -v ON_ERROR_STOP=1 -c "DELETE FROM builder_releases;" >/dev/null 2>&1; then
  echo "FAIL: Restored database allowed DELETE on builder_releases!" >&2
  exit 1
fi
echo "    Verified builder_release_immutable trigger blocks DELETE on restored database."

echo "==> [AC-037] PASS: Backup, isolated restore, row integrity, and immutability triggers verified."
