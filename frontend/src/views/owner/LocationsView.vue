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
        <div class="videx-card p-4 h-100">
          <div class="d-flex justify-content-between align-items-start mb-2">
            <div>
              <h6 class="fw-bold mb-0" style="color:#fff;">{{ loc.name }}</h6>
              <span class="badge small" style="background:rgba(52,211,153,.15);color:#34d399;">{{ $t('location.active') }}</span>
            </div>
            <div class="d-flex gap-1">
              <button class="btn btn-sm loc-btn-edit" @click="openModal(loc)" :title="$t('location.edit')">
                <i class="bi bi-pencil"></i>
              </button>
              <button class="btn btn-sm loc-btn-delete" @click="deleteLocation(loc.id)" :title="$t('location.delete')">
                <i class="bi bi-trash"></i>
              </button>
            </div>
          </div>
          <p class="text-muted small mb-1"><i class="bi bi-geo-alt me-1"></i>{{ loc.address }}</p>
          <p class="text-muted small mb-0">{{ loc.city }}, {{ loc.state }} {{ loc.postalCode }}</p>
          <p class="text-muted small mb-0">{{ loc.country }}</p>
        </div>
      </div>
    </div>

    <!-- Modal -->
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
</script>
