<template>
  <div>
    <div class="d-flex justify-content-between align-items-center mb-4">
      <h4 class="fw-bold mb-0" style="color:#fff;">{{ $t('location.storeLocations') }}</h4>
      <button class="btn btn-videx-primary" @click="openModal()" v-if="bizId">
        <i class="bi bi-plus-lg me-2"></i>{{ $t('location.addLocation') }}
      </button>
    </div>

    <div v-if="!bizId" class="alert alert-warning">
      <i class="bi bi-exclamation-triangle me-2"></i>
      {{ $t('location.createProfileFirst') }}
      <RouterLink to="/dashboard/profile" class="fw-semibold ms-1">{{ $t('dashboard.businessProfile') }}</RouterLink>
    </div>

    <div v-else-if="locations.length === 0" class="text-center py-5 text-muted">
      <i class="bi bi-geo-alt display-3"></i>
      <p class="mt-3">{{ $t('location.noLocations') }}</p>
    </div>

    <div v-else class="row g-3">
      <div class="col-md-6 col-lg-4" v-for="loc in locations" :key="loc.id">
        <div class="videx-card p-4 h-100 d-flex flex-column">
          <!-- Location header -->
          <div class="d-flex justify-content-between align-items-start mb-2">
            <div>
              <h6 class="fw-bold mb-0" style="color:#fff;">{{ loc.name }}</h6>
              <span class="badge small" style="background:rgba(52,211,153,.15);color:#34d399;">{{ $t('location.active') }}</span>
            </div>
            <div class="d-flex gap-1">
              <button class="btn btn-sm btn-outline-primary loc-btn-edit" @click="openModal(loc)" :title="$t('location.edit')">
                <i class="bi bi-pencil"></i>
              </button>
              <button class="btn btn-sm btn-outline-danger loc-btn-delete" @click="deleteLocation(loc.id)" :title="$t('location.delete')">
                <i class="bi bi-trash"></i>
              </button>
            </div>
          </div>
          <p class="text-muted small mb-1"><i class="bi bi-geo-alt me-1"></i>{{ loc.address }}</p>
          <p class="text-muted small mb-0">{{ loc.city }}, {{ loc.state }} {{ loc.postalCode }}</p>
          <p class="text-muted small mb-3">{{ loc.country }}</p>

          <!-- Zones section -->
          <div class="mt-auto">
            <div class="d-flex justify-content-between align-items-center mb-2">
              <span class="small fw-semibold" style="color:var(--gold);">
                <i class="bi bi-camera-video me-1"></i>{{ $t('zone.title') }}
              </span>
              <button class="btn btn-sm px-2 py-0"
                style="background:rgba(124,58,237,.12);border:1px solid rgba(124,58,237,.25);color:var(--purple2);font-size:.75rem;"
                @click="openZoneModal(loc.id)">
                <i class="bi bi-plus"></i> {{ $t('zone.addZone') }}
              </button>
            </div>
            <div v-if="loadingZones[loc.id]" class="text-muted small py-1">
              <div class="spinner-border spinner-border-sm me-1"></div>{{ $t('common.loading') }}
            </div>
            <div v-else-if="!zonesByLocation[loc.id] || zonesByLocation[loc.id].length === 0"
              class="text-muted small fst-italic">{{ $t('zone.noZones') }}</div>
            <ul v-else class="list-unstyled mb-0 d-flex flex-column gap-1">
              <li v-for="z in zonesByLocation[loc.id]" :key="z.id"
                class="d-flex justify-content-between align-items-center px-2 py-1 rounded"
                style="background:rgba(255,255,255,.04);">
                <span class="small" style="color:var(--text);">
                  <i class="bi bi-camera-video me-1" style="color:var(--muted);"></i>{{ z.name }}
                </span>
                <div class="d-flex gap-1">
                  <button class="btn btn-sm py-0 px-1 loc-btn-edit" @click="openZoneModal(loc.id, z)" :title="$t('zone.editZone')">
                    <i class="bi bi-pencil" style="font-size:.65rem;"></i>
                  </button>
                  <button class="btn btn-sm py-0 px-1 loc-btn-delete" @click="deleteZone(loc.id, z.id)" :title="$t('zone.delete')">
                    <i class="bi bi-trash" style="font-size:.65rem;"></i>
                  </button>
                </div>
              </li>
            </ul>
          </div>
        </div>
      </div>
    </div>

    <!-- Location Modal -->
    <div class="modal fade" id="locationModal" tabindex="-1" ref="modalRef">
      <div class="modal-dialog">
        <div class="modal-content">
          <div class="modal-header border-0 pb-0">
            <h5 class="modal-title fw-bold" style="color:#fff;">{{ editing ? $t('location.editLocation') : $t('location.addLocation') }}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
          </div>
          <form @submit.prevent="saveLocation">
            <div class="modal-body">
              <div class="row g-3">
                <div class="col-12">
                  <label class="form-label fw-semibold">{{ $t('location.locationNameRequired') }}</label>
                  <input type="text" class="form-control" v-model="form.name" required :placeholder="$t('location.mainBranchPlaceholder')" />
                </div>
                <div class="col-12">
                  <label class="form-label fw-semibold">{{ $t('location.streetAddressRequired') }}</label>
                  <input type="text" class="form-control" v-model="form.address" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label fw-semibold">{{ $t('location.cityRequired') }}</label>
                  <input type="text" class="form-control" v-model="form.city" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label fw-semibold">{{ $t('location.state') }}</label>
                  <input type="text" class="form-control" v-model="form.state" />
                </div>
                <div class="col-md-6">
                  <label class="form-label fw-semibold">{{ $t('location.countryRequired') }}</label>
                  <input type="text" class="form-control" v-model="form.country" required />
                </div>
                <div class="col-md-6">
                  <label class="form-label fw-semibold">{{ $t('location.postalCode') }}</label>
                  <input type="text" class="form-control" v-model="form.postalCode" />
                </div>
              </div>
            </div>
            <div class="modal-footer border-0 pt-0">
              <button type="button" class="btn" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);" data-bs-dismiss="modal">{{ $t('location.cancel') }}</button>
              <button type="submit" class="btn btn-videx-primary px-4" :disabled="saving">
                <span v-if="saving" class="spinner-border spinner-border-sm me-1"></span>
                {{ editing ? $t('location.saveChanges') : $t('location.addLocationBtn') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <!-- Zone Modal -->
    <div class="modal fade" id="zoneModal" tabindex="-1" ref="zoneModalRef">
      <div class="modal-dialog modal-sm">
        <div class="modal-content">
          <div class="modal-header border-0 pb-0">
            <h5 class="modal-title fw-bold" style="color:#fff;">{{ editingZone ? $t('zone.editZone') : $t('zone.addZone') }}</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
          </div>
          <form @submit.prevent="saveZone">
            <div class="modal-body">
              <div class="mb-3">
                <label class="form-label fw-semibold">{{ $t('zone.name') }} *</label>
                <input type="text" class="form-control" v-model="zoneForm.name" required
                  :placeholder="$t('zone.namePlaceholder')" />
              </div>
              <div class="mb-3">
                <label class="form-label fw-semibold">{{ $t('zone.description') }}</label>
                <input type="text" class="form-control" v-model="zoneForm.description"
                  :placeholder="$t('zone.descriptionPlaceholder')" />
              </div>
              <div class="mb-2">
                <label class="form-label fw-semibold">{{ $t('zone.cameraSlug') }}</label>
                <input type="text" class="form-control" v-model="zoneForm.cameraSlug"
                  :placeholder="$t('zone.cameraSlugPlaceholder')" />
                <div class="form-text text-muted" style="font-size:.75rem;">
                  {{ $t('zone.cameraSlugHint') }}
                </div>
              </div>
            </div>
            <div class="modal-footer border-0 pt-0">
              <button type="button" class="btn" style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);" data-bs-dismiss="modal">{{ $t('zone.cancel') }}</button>
              <button type="submit" class="btn btn-videx-primary px-4" :disabled="savingZone">
                <span v-if="savingZone" class="spinner-border spinner-border-sm me-1"></span>
                {{ editingZone ? $t('zone.saveChanges') : $t('zone.addZone') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.loc-btn-edit {
  background: rgba(124,58,237,.12); border: 1px solid rgba(124,58,237,.25);
  color: var(--purple2); transition: all .2s;
}
.loc-btn-edit:hover { background: rgba(124,58,237,.2); color: #fff; }
.loc-btn-delete {
  background: rgba(220,53,69,.1); border: 1px solid rgba(220,53,69,.2);
  color: #f87171; transition: all .2s;
}
.loc-btn-delete:hover { background: rgba(220,53,69,.2); color: #fff; }
</style>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { Modal } from 'bootstrap'
import { useBusinessStore } from '@/stores/business'
import { locationApi } from '@/api/locations'
import { zoneApi } from '@/api/zones'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'

const bizStore = useBusinessStore()
const { myBusiness } = storeToRefs(bizStore)
const { t } = useI18n()

const locations = ref([])
const saving = ref(false)
const editing = ref(null)
const modalRef = ref(null)
const bizId = ref(null)
let modalInstance = null

const form = reactive({ name: '', address: '', city: '', state: '', country: '', postalCode: '' })

// Zones state
const zonesByLocation = reactive({})
const loadingZones = reactive({})
const zoneModalRef = ref(null)
const savingZone = ref(false)
const editingZone = ref(null)
const activeLocationId = ref(null)
let zoneModalInstance = null
const zoneForm = reactive({ name: '', description: '', cameraSlug: '' })

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) {
    bizId.value = myBusiness.value.id
    await loadLocations()
  }
})

async function loadLocations() {
  if (!bizId.value) return
  const { data } = await locationApi.getByBusiness(bizId.value)
  locations.value = data
  // Load zones for each location
  for (const loc of data) {
    await loadZones(loc.id)
  }
}

async function loadZones(locationId) {
  loadingZones[locationId] = true
  try {
    const { data } = await zoneApi.getByLocation(locationId)
    zonesByLocation[locationId] = data
  } catch {
    zonesByLocation[locationId] = []
  } finally {
    loadingZones[locationId] = false
  }
}

function openModal(loc = null) {
  editing.value = loc
  if (loc) {
    Object.assign(form, { name: loc.name, address: loc.address, city: loc.city, state: loc.state || '', country: loc.country, postalCode: loc.postalCode || '' })
  } else {
    Object.keys(form).forEach(k => form[k] = '')
  }
  if (!modalInstance) modalInstance = new Modal(modalRef.value)
  modalInstance.show()
}

async function saveLocation() {
  saving.value = true
  try {
    if (editing.value) {
      await locationApi.update(bizId.value, editing.value.id, form)
    } else {
      await locationApi.create(bizId.value, form)
    }
    modalInstance.hide()
    await loadLocations()
  } catch (e) {
    alert(e.response?.data?.errors?.[0] || t('location.failedToSave'))
  } finally {
    saving.value = false
  }
}

async function deleteLocation(id) {
  if (!confirm(t('location.confirmDelete'))) return
  try {
    await locationApi.delete(bizId.value, id)
    await loadLocations()
  } catch (e) {
    alert(t('location.failedToDelete'))
  }
}

// ── Zone management ──────────────────────────────────────────────────────────

function openZoneModal(locationId, zone = null) {
  activeLocationId.value = locationId
  editingZone.value = zone
  if (zone) {
    zoneForm.name        = zone.name
    zoneForm.description = zone.description || ''
    zoneForm.cameraSlug  = zone.cameraSlug  || ''
  } else {
    zoneForm.name        = ''
    zoneForm.description = ''
    zoneForm.cameraSlug  = ''
  }
  if (!zoneModalInstance) zoneModalInstance = new Modal(zoneModalRef.value)
  zoneModalInstance.show()
}

async function saveZone() {
  savingZone.value = true
  try {
    if (editingZone.value) {
      await zoneApi.update(activeLocationId.value, editingZone.value.id, zoneForm)
    } else {
      await zoneApi.create(activeLocationId.value, zoneForm)
    }
    zoneModalInstance.hide()
    await loadZones(activeLocationId.value)
  } catch (e) {
    alert(e.response?.data?.errors?.[0] || t('zone.failedToSave'))
  } finally {
    savingZone.value = false
  }
}

async function deleteZone(locationId, zoneId) {
  if (!confirm(t('zone.confirmDelete'))) return
  try {
    await zoneApi.delete(locationId, zoneId)
    await loadZones(locationId)
  } catch (e) {
    alert(t('zone.failedToDelete'))
  }
}
</script>
