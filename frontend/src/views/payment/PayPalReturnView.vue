<template>
  <div class="container py-5 text-center">
    <div v-if="loading">
      <div class="spinner-border text-primary mb-3"></div>
      <p>{{ $t('subscription.confirmingSubscription') }}</p>
    </div>
    <div v-else-if="success" class="text-success">
      <i class="bi bi-check-circle-fill display-1 mb-3 d-block"></i>
      <h3>{{ $t('subscription.subscriptionActivated') }}</h3>
      <RouterLink to="/dashboard/subscription" class="btn btn-primary mt-3">
        {{ $t('dashboard.subscription') }}
      </RouterLink>
    </div>
    <div v-else class="text-danger">
      <i class="bi bi-x-circle-fill display-1 mb-3 d-block"></i>
      <h3>{{ $t('subscription.failed') }}</h3>
      <p>{{ error }}</p>
      <RouterLink to="/dashboard/subscription" class="btn btn-outline-secondary mt-3">
        {{ $t('subscription.subscribeNow') }}
      </RouterLink>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { subscriptionApi } from '@/api/subscriptions'
import { useI18n } from 'vue-i18n'

const route = useRoute()
const { t } = useI18n()
const loading = ref(true)
const success = ref(false)
const error = ref('')

onMounted(async () => {
  // PayPal returns subscription_id, token, and our custom videx_sub_id appended by the backend
  const externalSubscriptionId = route.query.subscription_id
  const videxSubId = route.query.videx_sub_id

  if (!externalSubscriptionId) {
    error.value = t('subscription.failed')
    loading.value = false
    return
  }

  try {
    await subscriptionApi.confirmPayPal({
      externalSubscriptionId: externalSubscriptionId,
      subscriptionId: videxSubId || '00000000-0000-0000-0000-000000000000'
    })
    success.value = true
  } catch (e) {
    error.value = e.response?.data?.error || t('subscription.failed')
  } finally {
    loading.value = false
  }
})
</script>
