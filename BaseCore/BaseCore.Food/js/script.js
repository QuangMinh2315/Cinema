(function($) {

  "use strict";

  function escapeHtml(value) {
    return String(value ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function formatPrice(value) {
    return new Intl.NumberFormat("vi-VN", {
      style: "currency",
      currency: "VND",
      maximumFractionDigits: 0
    }).format(value || 0);
  }

  function buildCategoryItem(category) {
    return [
      '<a href="#trending-products" class="nav-link category-item swiper-slide" data-category-id="', category.id, '">',
      '<img src="', escapeHtml(category.iconUrl || "images/icon-vegetables-broccoli.png"), '" alt="', escapeHtml(category.name), '">',
      '<h3 class="category-title">', escapeHtml(category.name), '</h3>',
      "</a>"
    ].join("");
  }

  function buildProductCard(product, asSwiperSlide) {
    var badge = product.badgeText
      ? '<span class="badge bg-success position-absolute m-3">' + escapeHtml(product.badgeText) + "</span>"
      : "";

    var originalPrice = product.originalPrice
      ? '<span class="text-decoration-line-through text-muted small ms-2">' + escapeHtml(formatPrice(product.originalPrice)) + "</span>"
      : "";

    var wrapperClass = asSwiperSlide ? "product-item swiper-slide" : "product-item";

    return [
      '<div class="', wrapperClass, '">',
      badge,
      '<a href="#" class="btn-wishlist"><svg width="24" height="24"><use xlink:href="#heart"></use></svg></a>',
      "<figure>",
      '<a href="index.html" title="', escapeHtml(product.name), '">',
      '<img src="', escapeHtml(product.imageUrl || "images/thumb-bananas.png"), '" class="tab-image" alt="', escapeHtml(product.name), '">',
      "</a>",
      "</figure>",
      "<h3>", escapeHtml(product.name), "</h3>",
      '<span class="qty">', escapeHtml(product.unit || "1 unit"), '</span>',
      '<span class="rating"><svg width="24" height="24" class="text-primary"><use xlink:href="#star-solid"></use></svg> ',
      escapeHtml(Number(product.rating || 0).toFixed(1)),
      "</span>",
      '<span class="price">', escapeHtml(formatPrice(product.price)), originalPrice, "</span>",
      '<div class="d-flex align-items-center justify-content-between">',
      '<div class="input-group product-qty">',
      '<span class="input-group-btn">',
      '<button type="button" class="quantity-left-minus btn btn-danger btn-number" data-type="minus">',
      '<svg width="16" height="16"><use xlink:href="#minus"></use></svg>',
      "</button>",
      "</span>",
      '<input type="text" class="form-control input-number quantity-input" value="1">',
      '<span class="input-group-btn">',
      '<button type="button" class="quantity-right-plus btn btn-success btn-number" data-type="plus">',
      '<svg width="16" height="16"><use xlink:href="#plus"></use></svg>',
      "</button>",
      "</span>",
      "</div>",
      '<a href="#" class="nav-link">Add to Cart <iconify-icon icon="uil:shopping-cart"></iconify-icon></a>',
      "</div>",
      "</div>"
    ].join("");
  }

  function renderCategories(categories) {
    var wrapper = document.querySelector(".category-carousel .swiper-wrapper");
    if (!wrapper || !Array.isArray(categories) || categories.length === 0) {
      return;
    }

    wrapper.innerHTML = categories.map(buildCategoryItem).join("");
  }

  function renderTrending(products) {
    var grid = document.querySelector(".product-grid");
    if (!grid || !Array.isArray(products) || products.length === 0) {
      return;
    }

    grid.innerHTML = products.map(function(product) {
      return '<div class="col">' + buildProductCard(product, false) + "</div>";
    }).join("");
  }

  function renderCarousels(bestSelling, popular, justArrived) {
    var wrappers = document.querySelectorAll(".products-carousel .swiper-wrapper");
    var groups = [bestSelling, popular, justArrived];

    wrappers.forEach(function(wrapper, index) {
      var products = groups[index] || [];
      if (!products.length) {
        return;
      }

      wrapper.innerHTML = products.map(function(product) {
        return buildProductCard(product, true);
      }).join("");
    });
  }

  async function loadStorefrontData() {
    try {
      var response = await fetch("/api/storefront/home");
      if (!response.ok) {
        throw new Error("Cannot load storefront data");
      }

      var payload = await response.json();
      renderCategories(payload.categories);
      renderTrending(payload.trending);
      renderCarousels(payload.bestSelling, payload.popular, payload.justArrived);
    } catch (error) {
      console.error(error);
    }
  }

  var initPreloader = function() {
    $(document).ready(function() {
      $("body").addClass("preloader-site");
    });

    $(window).on("load", function() {
      $(".preloader-wrapper").fadeOut();
      $("body").removeClass("preloader-site");
    });
  };

  var initChocolat = function() {
    Chocolat(document.querySelectorAll(".image-link"), {
      imageSize: "contain",
      loop: true
    });
  };

  var initSwiper = function() {
    new Swiper(".main-swiper", {
      speed: 500,
      pagination: {
        el: ".swiper-pagination",
        clickable: true
      }
    });

    new Swiper(".category-carousel", {
      slidesPerView: 6,
      spaceBetween: 30,
      speed: 500,
      navigation: {
        nextEl: ".category-carousel-next",
        prevEl: ".category-carousel-prev"
      },
      breakpoints: {
        0: { slidesPerView: 2 },
        768: { slidesPerView: 3 },
        991: { slidesPerView: 4 },
        1500: { slidesPerView: 6 }
      }
    });

    new Swiper(".brand-carousel", {
      slidesPerView: 4,
      spaceBetween: 30,
      speed: 500,
      navigation: {
        nextEl: ".brand-carousel-next",
        prevEl: ".brand-carousel-prev"
      },
      breakpoints: {
        0: { slidesPerView: 2 },
        768: { slidesPerView: 2 },
        991: { slidesPerView: 3 },
        1500: { slidesPerView: 4 }
      }
    });

    document.querySelectorAll(".products-carousel").forEach(function(element) {
      var section = element.closest("section");
      var nextEl = section ? section.querySelector(".products-carousel-next") : null;
      var prevEl = section ? section.querySelector(".products-carousel-prev") : null;

      new Swiper(element, {
        slidesPerView: 5,
        spaceBetween: 30,
        speed: 500,
        navigation: {
          nextEl: nextEl,
          prevEl: prevEl
        },
        breakpoints: {
          0: { slidesPerView: 1 },
          768: { slidesPerView: 3 },
          991: { slidesPerView: 4 },
          1500: { slidesPerView: 5 }
        }
      });
    });
  };

  var initProductQty = function() {
    $(".product-qty").each(function() {
      var $product = $(this);

      $product.find(".quantity-right-plus").off("click").on("click", function(e) {
        e.preventDefault();
        var quantity = parseInt($product.find(".quantity-input").val(), 10) || 0;
        $product.find(".quantity-input").val(quantity + 1);
      });

      $product.find(".quantity-left-minus").off("click").on("click", function(e) {
        e.preventDefault();
        var quantity = parseInt($product.find(".quantity-input").val(), 10) || 0;
        if (quantity > 1) {
          $product.find(".quantity-input").val(quantity - 1);
        }
      });
    });
  };

  var initJarallax = function() {
    jarallax(document.querySelectorAll(".jarallax"));

    jarallax(document.querySelectorAll(".jarallax-keep-img"), {
      keepImg: true
    });
  };

  $(document).ready(async function() {
    initPreloader();
    await loadStorefrontData();
    initSwiper();
    initProductQty();
    initJarallax();
    initChocolat();
  });

})(jQuery);
