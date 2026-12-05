import axiosClient from '../api/axiosClient';

export const categoryService = {
  async getCategories() {
    const { data } = await axiosClient.get('/categories');
    return data;
  },
  async createCategory(payload) {
    const { data } = await axiosClient.post('/categories', payload);
    return data;
  },
};
