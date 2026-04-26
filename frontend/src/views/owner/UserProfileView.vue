<template>
  <div>
    <h4 class="fw-bold mb-4" style="color:#fff;">{{ $t('userProfile.title') }}</h4>

    <div class="videx-card p-4" style="max-width:520px;">
      <div class="alert alert-success alert-dismissible" v-if="successMsg">
        {{ successMsg }}
        <button type="button" class="btn-close" @click="successMsg = ''"></button>
      </div>
      <div class="alert alert-danger" v-if="errorMsg">{{ errorMsg }}</div>

      <!-- Avatar -->
      <div class="text-center mb-4">
        <div class="avatar-wrap mx-auto mb-3" @click="triggerFileInput" :title="$t('userProfile.changePicture')">
          <img v-if="currentAvatarUrl" :src="currentAvatarUrl" class="avatar-img" alt="avatar" />
          <div v-else class="avatar-initials">{{ initials }}</div>
          <div class="avatar-overlay">
            <span v-if="uploadingPicture" class="spinner-border spinner-border-sm text-white"></span>
            <i v-else class="bi bi-camera-fill fs-5 text-white"></i>
          </div>
        </div>
        <input type="file" ref="pictureInput" accept="image/*" class="d-none" @change="onPictureSelected" />
        <div class="fw-semibold" style="color:#fff;">{{ auth.user?.firstName }} {{ auth.user?.lastName }}</div>
        <small class="text-muted">{{ auth.user?.email }}</small>
        <span class="badge rounded-pill ms-2 small" style="background:rgba(124,58,237,.2);color:var(--purple2);">{{ auth.user?.role }}</span>
        <div class="text-muted mt-1" style="font-size:.72rem;">{{ $t('userProfile.clickAvatarToChange') }}</div>
      </div>

      <form @submit.prevent="handleSubmit">

        <!-- Name -->
        <div class="row g-3 mb-3">
          <div class="col-6">
            <label class="form-label fw-semibold">{{ $t('auth.firstName') }} *</label>
            <input type="text" class="form-control" v-model="form.firstName" required />
          </div>
          <div class="col-6">
            <label class="form-label fw-semibold">{{ $t('auth.lastName') }} *</label>
            <input type="text" class="form-control" v-model="form.lastName" required />
          </div>
        </div>

        <!-- Notification email -->
        <div class="mb-3">
          <label class="form-label fw-semibold">
            <i class="bi bi-bell me-1" style="color:var(--gold);"></i>{{ $t('userProfile.notificationEmail') }}
          </label>
          <input type="email" class="form-control" v-model="form.notificationEmail"
            :placeholder="auth.user?.email" />
          <div class="form-text">{{ $t('userProfile.notificationEmailHint') }}</div>
        </div>

        <hr class="my-4" />
        <p class="small text-muted mb-3">{{ $t('userProfile.leavePasswordBlank') }}</p>

        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('userProfile.currentPassword') }}</label>
          <input type="password" class="form-control" v-model="form.currentPassword"
            autocomplete="current-password" />
        </div>
        <div class="mb-3">
          <label class="form-label fw-semibold">{{ $t('userProfile.newPassword') }}</label>
          <input type="password" class="form-control" v-model="form.newPassword"
            autocomplete="new-password" />
        </div>

        <div class="mt-4">
          <button type="submit" class="btn btn-videx-primary px-5" :disabled="saving">
            <span v-if="saving" class="spinner-border spinner-border-sm me-2"></span>
            {{ $t('common.saveChanges') }}
          </button>
        </div>
      </form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { userProfileApi } from '@/api/userProfile'
import { getMediaUrl } from '@/utils/media'
import { useI18n } from 'vue-i18n'

const auth = useAuthStore()
const { t } = useI18n()

const saving         = ref(false)
const uploadingPicture = ref(false)
const successMsg     = ref('')
const errorMsg       = ref('')
const pictureInput   = ref(null)

const form = reactive({
  firstName:         '',
  lastName:          '',
  notificationEmail: '',
  currentPassword:   '',
  newPassword:       ''
})

const initials = computed(() => {
  const f = auth.user?.firstName?.[0] || ''
  const l = auth.user?.lastName?.[0]  || ''
  return `${f}${l}`.toUpperCase() || '?'
})

const currentAvatarUrl = computed(() => {
  const url = auth.user?.profilePictureUrl
  return url ? getMediaUrl(url) : null
})

onMounted(() => {
  form.firstName         = auth.user?.firstName         || ''
  form.lastName          = auth.user?.lastName          || ''
  form.notificationEmail = auth.user?.notificationEmail || ''
})

function triggerFileInput() {
  pictureInput.value?.click()
}

async function onPictureSelected(event) {
  const file = event.target.files?.[0]
  if (!file) return
  uploadingPicture.value = true
  errorMsg.value = ''
  try {
    const { data } = await userProfileApi.uploadPicture(file)
    auth.setAuth({
      userId:            data.userId,
      email:             data.email,
      firstName:         data.firstName,
      lastName:          data.lastName,
      role:              data.role,
      profilePictureUrl: data.profilePictureUrl,
      notificationEmail: data.notificationEmail,
    })
    successMsg.value = t('userProfile.pictureUpdated')
  } catch (e) {
    errorMsg.value = e.response?.data?.error || t('userProfile.pictureUploadFailed')
  } finally {
    uploadingPicture.value = false
    if (pictureInput.value) pictureInput.value.value = ''
  }
}

async function handleSubmit() {
  saving.value     = true
  successMsg.value = ''
  errorMsg.value   = ''
  try {
    const { data } = await userProfileApi.update({
      firstName:         form.firstName,
      lastName:          form.lastName,
      notificationEmail: form.notificationEmail || null,
      currentPassword:   form.currentPassword || null,
      newPassword:       form.newPassword     || null,
    })
    auth.setAuth({
      token:             auth.token,
      userId:            data.userId,
      email:             data.email,
      firstName:         data.firstName,
      lastName:          data.lastName,
      role:              data.role,
      profilePictureUrl: data.profilePictureUrl,
      notificationEmail: data.notificationEmail,
    })
    form.currentPassword = ''
    form.newPassword     = ''
    successMsg.value = t('userProfile.savedSuccessfully')
  } catch (e) {
    errorMsg.value = e.response?.data?.error || t('userProfile.failedToSave')
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.avatar-wrap {
  position: relative;
  width: 90px; height: 90px;
  border-radius: 50%;
  cursor: pointer;
  overflow: hidden;
  box-shadow: 0 4px 16px rgba(124,58,237,.25);
}
.avatar-img {
  width: 100%; height: 100%;
  object-fit: cover;
  display: block;
}
.avatar-initials {
  width: 100%; height: 100%;
  background: var(--videx-gradient);
  display: flex; align-items: center; justify-content: center;
  font-size: 1.8rem; font-weight: 700; color: #fff;
}
.avatar-overlay {
  position: absolute; inset: 0;
  background: rgba(0,0,0,.45);
  display: flex; align-items: center; justify-content: center;
  opacity: 0;
  transition: opacity .2s;
}
.avatar-wrap:hover .avatar-overlay { opacity: 1; }
</style>
