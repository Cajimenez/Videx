<template>
  <div>
    <h4 class="fw-bold mb-4" style="color:#fff;">{{ $t('business.profile') }}</h4>

    <div v-if="!myBusiness && !showForm" class="text-center py-5">
      <i class="bi bi-shop display-3 text-muted"></i>
      <h5 class="mt-3 fw-bold">{{ $t('business.noBusinessYet') }}</h5>
      <p class="text-muted">{{ $t('business.noBusinessDesc') }}</p>
      <button class="btn btn-videx-primary px-5 py-2" @click="showForm = true">
        <i class="bi bi-plus-lg me-2"></i>{{ $t('business.createBusiness') }}
      </button>
    </div>

    <div v-else class="videx-card p-4" style="max-width:640px;">
      <div class="alert alert-success alert-dismissible" v-if="successMsg">
        {{ successMsg }}
        <button type="button" class="btn-close" @click="successMsg = ''"></button>
      </div>
      <div class="alert alert-danger" v-if="errorMsg">{{ errorMsg }}</div>

      <!-- Logo upload -->
      <div class="mb-4 text-center" v-if="myBusiness">
        <div class="biz-logo-upload mx-auto mb-2" @click="logoInput?.click()">
          <img v-if="myBusiness.logoUrl" :src="getMediaUrl(myBusiness.logoUrl)" alt="logo"
            class="w-100 h-100 rounded-circle" style="object-fit:cover" />
          <i v-else class="bi bi-camera fs-2 text-muted"></i>
          <div class="logo-overlay"><i class="bi bi-upload text-white fs-5"></i></div>
        </div>
        <input type="file" ref="logoInput" accept="image/*" class="d-none" @change="uploadLogo" />
        <small class="text-muted">{{ $t('business.clickToChangeLogo') }}</small>
      </div>

      <form @submit.prevent="handleSubmit">
        <div class="row g-3">
          <div class="col-12">
            <label class="form-label fw-semibold">{{ $t('business.businessNameRequired') }}</label>
            <input type="text" class="form-control" v-model="form.name" required />
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('business.categoryRequired') }}</label>
            <select class="form-select" v-model="form.category" required>
              <option v-for="c in categories" :key="c" :value="c">{{ c }}</option>
            </select>
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('business.phone') }}</label>
            <input type="tel" class="form-control" v-model="form.phone" />
          </div>
          <div class="col-12">
            <label class="form-label fw-semibold">{{ $t('business.description') }}</label>
            <textarea class="form-control" rows="3" v-model="form.description"
              :placeholder="$t('business.describeYourBusiness')"></textarea>
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('business.website') }}</label>
            <input type="url" class="form-control" v-model="form.website" :placeholder="$t('business.websitePlaceholder')" />
          </div>
          <div class="col-md-6">
            <label class="form-label fw-semibold">{{ $t('business.email') }}</label>
            <input type="email" class="form-control" v-model="form.email" />
          </div>
        </div>
        <div class="mt-4 d-flex gap-2">
          <button type="submit" class="btn btn-videx-primary px-5" :disabled="saving">
            <span v-if="saving" class="spinner-border spinner-border-sm me-2"></span>
            {{ myBusiness ? $t('common.saveChanges') : $t('business.createBusiness') }}
          </button>
          <button v-if="!myBusiness" type="button" class="btn"
            style="background:var(--bg3);border:1px solid var(--border2);color:var(--muted);"
            @click="showForm = false">{{ $t('common.cancel') }}</button>
        </div>
      </form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useBusinessStore } from '@/stores/business'
import { businessApi } from '@/api/businesses'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import { getMediaUrl } from '@/utils/media'

const bizStore = useBusinessStore()
const { myBusiness } = storeToRefs(bizStore)
const { t } = useI18n()
const showForm = ref(false)
const saving = ref(false)
const successMsg = ref('')
const errorMsg = ref('')
const logoInput = ref(null)

const categories = [
  // General
  'Restaurant', 'Retail Store', 'Warehouse', 'Office', 'Hotel', 'Gym',
  'Pharmacy', 'Supermarket', 'Bar / Nightclub', 'School', 'Parking Lot',
  // Sports venues
  'Padel Court', 'Soccer 5 Field', 'Soccer 7 Field', 'Full Soccer Field',
  'Basketball Court', 'Tennis Court', 'Volleyball Court', 'Baseball Field',
  'Swimming Pool', 'Gym / CrossFit', 'Martial Arts / Boxing',
  'Bowling Alley', 'Sports Complex',
  // Other
  'Other',
]

const form = reactive({ name: '', description: '', category: 'Restaurant', website: '', phone: '', email: '' })

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) fillForm()
})

function fillForm() {
  Object.assign(form, {
    name: myBusiness.value.name,
    description: myBusiness.value.description || '',
    category: myBusiness.value.category,
    website: myBusiness.value.website || '',
    phone: myBusiness.value.phone || '',
    email: myBusiness.value.email || ''
  })
}

async function handleSubmit() {
  saving.value = true
  successMsg.value = ''
  errorMsg.value = ''
  try {
    if (myBusiness.value) {
      await bizStore.update(myBusiness.value.id, form)
    } else {
      await bizStore.create(form)
      showForm.value = false
    }
    successMsg.value = t('business.savedSuccessfully')
  } catch (e) {
    errorMsg.value = e.response?.data?.errors?.[0] || e.response?.data?.error || t('business.failedToSave')
  } finally {
    saving.value = false
  }
}

async function uploadLogo(e) {
  const file = e.target.files[0]
  if (!file || !myBusiness.value) return
  try {
    await businessApi.uploadLogo(myBusiness.value.id, file)
    await bizStore.fetchMy()
    successMsg.value = t('business.logoUpdated')
  } catch {
    errorMsg.value = t('business.failedToUploadLogo')
  }
}
</script>

<style scoped>
.biz-logo-upload {
  width: 100px; height: 100px;
  border-radius: 50%;
  background: rgba(240,165,0,.08);
  display: flex; align-items: center; justify-content: center;
  cursor: pointer; position: relative; overflow: hidden;
  border: 2px dashed rgba(240,165,0,.35);
  transition: border-color .2s;
}
.biz-logo-upload:hover { border-color: var(--gold); }
.logo-overlay {
  position: absolute; inset: 0;
  background: rgba(0,0,0,0.55);
  display: flex; align-items: center; justify-content: center;
  opacity: 0; transition: opacity 0.2s;
}
.biz-logo-upload:hover .logo-overlay { opacity: 1; }
</style>
